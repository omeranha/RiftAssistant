#nullable enable annotations
#nullable disable warnings
using System.IO;
using RiftAssistant.GameFiles;

namespace RiftAssistant.Model;

internal sealed class Experience
{
	public readonly long[] ParagonExpLevel = new long[20001];

	public readonly long[] ParagonTableTotal = new long[20001];

	internal Experience()
	{
		ParagonExpLevel[0] = 0L;
		ParagonTableTotal[0] = 0L;
		long num = 0L;
		byte[] byte_ = File.ReadAllBytes(GameDataCache.PathOf("experience_paragon.bin"));
		int num2 = 0;
		using DataReader dataReader = new DataReader(byte_);
		while (dataReader.Stream.Position < dataReader.Stream.Length)
		{
			num2++;
			if (num2 >= ParagonExpLevel.Length)
			{
				break;
			}
			long num3 = dataReader.ReadPackedInt64();
			ParagonExpLevel[num2] = num3;
			num += num3;
			ParagonTableTotal[num2] = num;
		}
	}
}
