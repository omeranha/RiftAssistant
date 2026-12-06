using System;

namespace RiftAssistant.Modules;

internal abstract class Module : IDisposable
{
	public bool Show = true;

	public readonly ModuleConditionEvaluator moduleConditionEvaluator;

	public float opacity;

	public ITransparent[] transparents = null!;

	public bool fadeOutEnabled = true;

	public bool bool_2 = true;

	public long fadeEndTicks;

	public int fadeInMs = 130;

	public int fadeOutMs = 130;


	public bool bool_3 = true;

	protected Module(bool enabled, Conditions? conditions = null)
	{
		Overlay.Instance.modules.Add(this);
		Show = enabled;
		moduleConditionEvaluator = new ModuleConditionEvaluator(conditions);
	}

	public virtual void Dispose()
	{
		Overlay.Instance.modules.Remove(this);
	}

	protected void SetTransparentComponents(params ITransparent[] backgroundBrush)
	{
		int count = 0;
		for (int i = 0; i < backgroundBrush.Length; i++) {
			if (backgroundBrush[i] != null) {
				count++;
			}
		}
		transparents = new ITransparent[count];
		count = 0;
		for (int j = 0; j < backgroundBrush.Length; j++) {
			if (backgroundBrush[j] != null) {
				transparents[count] = backgroundBrush[j];
				count++;
			}
		}
	}

	public virtual bool UpdateVisibility(bool isParentVisible)
	{
		return moduleConditionEvaluator.UpdateVisibilityAndOpacity(this, isParentVisible);
	}
}
