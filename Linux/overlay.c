#define _GNU_SOURCE
// X11 presenter for LinuxSurface.cs. The X server gets a read-only view.
// The producer publishes a frame by setting ready. Only clear it after X has
// finished copying the pixels. When inactive, acknowledge and discard frames.
#include <fcntl.h>
#include <signal.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#include <sys/prctl.h>
#include <sys/stat.h>
#include <time.h>
#include <unistd.h>
#include <xcb/shape.h>
#include <xcb/shm.h>
#include <xcb/xcb.h>

enum { HEADER = 64, CAPACITY = 64 * 1024 * 1024, MAGIC = 0x31544152 };
struct frame {
  uint32_t magic, ready, visible, width, height;
};
static const char *title;
static xcb_connection_t *c;

static void check(xcb_void_cookie_t cookie, const char *what) {
  xcb_generic_error_t *e = xcb_request_check(c, cookie);
  if (e) {
    fprintf(stderr, "%s: X11 error %d\n", what, e->error_code);
    exit(1);
  }
}

static long long millis(void) {
  struct timespec t;
  clock_gettime(CLOCK_MONOTONIC, &t);
  return 1000LL * t.tv_sec + t.tv_nsec / 1000000;
}

static xcb_visualid_t visual32(xcb_screen_t *s) {
  for (xcb_depth_iterator_t d = xcb_screen_allowed_depths_iterator(s); d.rem;
       xcb_depth_next(&d)) {
    if (d.data->depth != 32)
      continue;
    for (xcb_visualtype_iterator_t v = xcb_depth_visuals_iterator(d.data);
         v.rem; xcb_visualtype_next(&v))
      if (v.data->_class == XCB_VISUAL_CLASS_TRUE_COLOR &&
          v.data->red_mask == 0xff0000 && v.data->blue_mask == 255)
        return v.data->visual_id;
  }
  return 0;
}
// Wine's virtual origin is the primary display. XWayland's origin is the
// upper-left corner of the whole layout. Read the actual game client position.
static int client_origin(xcb_window_t root, xcb_atom_t active, int *x, int *y) {
  xcb_get_property_reply_t *r = xcb_get_property_reply(
      c, xcb_get_property(c, 0, root, active, XCB_ATOM_WINDOW, 0, 1), NULL);
  xcb_window_t id = XCB_WINDOW_NONE;
  if (r && xcb_get_property_value_length(r) == 4)
    memcpy(&id, xcb_get_property_value(r), 4);
  free(r);
  if (!id)
    return 0;
  r = xcb_get_property_reply(c,
                             xcb_get_property(c, 0, id, XCB_ATOM_WM_NAME,
                                              XCB_GET_PROPERTY_TYPE_ANY, 0, 64),
                             NULL);

  int game = r && (size_t)xcb_get_property_value_length(r) == strlen(title) &&
             !memcmp(xcb_get_property_value(r), title, strlen(title));
  free(r);
  if (!game)
    return 0;
  xcb_translate_coordinates_reply_t *pos = xcb_translate_coordinates_reply(
      c, xcb_translate_coordinates(c, id, root, 0, 0), NULL);
  if (!pos)
    return 0;
  *x = pos->dst_x;
  *y = pos->dst_y;
  free(pos);
  return 1;
}

int main(int argc, char **argv) {
  if (argc != 3 || !*argv[2]) {
    fprintf(stderr, "Usage: rift-present FRAME_FILE GAME_WINDOW_TITLE\n");
    return 2;
  }
  title = argv[2];
  prctl(PR_SET_PDEATHSIG, SIGTERM);
  int fd = open(argv[1], O_RDWR | O_NOFOLLOW | O_CLOEXEC);
  struct stat st;
  if (fd < 0 || fstat(fd, &st) || !S_ISREG(st.st_mode) || st.st_size != 0 ||
      st.st_uid != getuid() || (st.st_mode & 077) || st.st_nlink != 1) {
    fprintf(stderr, "Expected an empty private frame file\n");
    return 3;
  }
  if (fallocate(fd, 0, 0, CAPACITY)) {
    perror("Allocating overlay buffer");
    return 4;
  }
  struct frame *frame =
      mmap(NULL, HEADER, PROT_READ | PROT_WRITE, MAP_SHARED, fd, 0);
  if (frame == MAP_FAILED) {
    perror("Mapping overlay buffer");
    return 4;
  }
  int idx = 0;
  c = xcb_connect(NULL, &idx);
  if (xcb_connection_has_error(c))
    return 5;
  xcb_screen_iterator_t screens = xcb_setup_roots_iterator(xcb_get_setup(c));
  while (idx-- > 0)
    xcb_screen_next(&screens);
  xcb_screen_t *s = screens.data;
  xcb_visualid_t visual = visual32(s);
  if (!visual) {
    fprintf(stderr, "No ARGB visual\n");
    return 6;
  }
  xcb_shm_seg_t seg = xcb_generate_id(c);
  check(xcb_shm_attach_fd_checked(c, seg, fd, 1), "MIT-SHM");
  xcb_colormap_t map = xcb_generate_id(c);
  check(xcb_create_colormap_checked(c, XCB_COLORMAP_ALLOC_NONE, map, s->root,
                                    visual),
        "colormap");
  xcb_window_t w = xcb_generate_id(c);
  uint32_t values[] = {0, 0, 1, map};
  check(xcb_create_window_checked(c, 32, w, s->root, 0, 0, 1, 1, 0,
                                  XCB_WINDOW_CLASS_INPUT_OUTPUT, visual,
                                  XCB_CW_BACK_PIXEL | XCB_CW_BORDER_PIXEL |
                                      XCB_CW_OVERRIDE_REDIRECT |
                                      XCB_CW_COLORMAP,
                                  values),
        "create");
  const char name[] = "RiftAssistant Linux";
  xcb_change_property(c, XCB_PROP_MODE_REPLACE, w, XCB_ATOM_WM_NAME,
                      XCB_ATOM_STRING, 8, strlen(name), name);
  // Transparent to mouse and keyboard. Never take focus from the game.
  check(xcb_shape_rectangles_checked(c, XCB_SHAPE_SO_SET, XCB_SHAPE_SK_INPUT,
                                     XCB_CLIP_ORDERING_UNSORTED, w, 0, 0, 0,
                                     NULL),
        "empty input region");
  xcb_gcontext_t gc = xcb_generate_id(c);
  check(xcb_create_gc_checked(c, gc, w, 0, NULL), "GC");
  const char key[] = "_NET_ACTIVE_WINDOW";
  xcb_intern_atom_reply_t *a = xcb_intern_atom_reply(
      c, xcb_intern_atom(c, 1, sizeof(key) - 1, key), NULL);
  if (!a || !a->atom) {
    fprintf(stderr, "The window manager must support _NET_ACTIVE_WINDOW\n");
    return 7;
  }
  xcb_atom_t active = a->atom;
  free(a);
  int x = 0, y = 0, focused = 0;
  long long nextCheck = 0;
  int shown = 0;
  uint32_t rect[4] = {0};
  long long seen = millis();
  frame->magic = MAGIC;
  puts("ready");
  fflush(stdout);
  fprintf(stderr, "Ready: 32-bit overlay 0x%x\n", w);
  while (!xcb_connection_has_error(c)) {
    xcb_generic_event_t *ev;
    while ((ev = xcb_poll_for_event(c)))
      free(ev);
    int ready = __atomic_load_n(&frame->ready, __ATOMIC_ACQUIRE);
    int display = __atomic_load_n(&frame->visible, __ATOMIC_ACQUIRE);
    long long now = millis();
    if (display && now >= nextCheck) {
      focused = client_origin(s->root, active, &x, &y);
      nextCheck = now + 75;
    }
    if (!display || !focused || (!ready && now - seen > 750)) {
      if (shown) {
        xcb_unmap_window(c, w);
        xcb_flush(c);
        shown = 0;
      }
      if (ready)
        __atomic_store_n(&frame->ready, 0, __ATOMIC_RELEASE);
      usleep(12000);
      continue;
    }
    if (!ready) {
      usleep(2500);
      continue;
    }
    seen = now;
    uint32_t width = frame->width, height = frame->height;
    if (!width || !height || width > 16384 || height > 16384 ||
        width * height > (CAPACITY - HEADER) / 4) {
      fprintf(stderr, "Invalid frame dimensions\n");
      return 8;
    }
    uint32_t next[] = {x, y, width, height};
    if (memcmp(rect, next, sizeof(rect))) {
      memcpy(rect, next, sizeof(rect));
      xcb_configure_window(c, w,
                           XCB_CONFIG_WINDOW_X | XCB_CONFIG_WINDOW_Y |
                               XCB_CONFIG_WINDOW_WIDTH |
                               XCB_CONFIG_WINDOW_HEIGHT,
                           rect);
    }
    if (!shown) {
      uint32_t above = XCB_STACK_MODE_ABOVE;
      xcb_configure_window(c, w, XCB_CONFIG_WINDOW_STACK_MODE, &above);
      check(xcb_map_window_checked(c, w), "map");
      fprintf(stderr, "Visible: %ux%u at %d,%d\n", width, height, x, y);
      shown = 1;
    }
    check(xcb_shm_put_image_checked(c, w, gc, width, height, 0, 0, width,
                                    height, 0, 0, 32, XCB_IMAGE_FORMAT_Z_PIXMAP,
                                    0, seg, HEADER),
          "frame");
    __atomic_store_n(&frame->ready, 0, __ATOMIC_RELEASE);
  }
  return 1;
}
