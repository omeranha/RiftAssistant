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
		long cumulativeExp = 0L;
		byte[] fileBytes = File.ReadAllBytes(GameDataCache.PathOf("experience_paragon.bin"));
		int level = 0;
		using DataReader dataReader = new DataReader(fileBytes);
		while (dataReader.Stream.Position < dataReader.Stream.Length)
		{
			level++;
			if (level >= ParagonExpLevel.Length)
			{
				break;
			}
			long expForLevel = dataReader.ReadPackedInt64();
			ParagonExpLevel[level] = expForLevel;
			cumulativeExp += expForLevel;
			ParagonTableTotal[level] = cumulativeExp;
		}
	}
}
