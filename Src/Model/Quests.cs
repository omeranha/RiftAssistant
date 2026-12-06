#nullable enable annotations
#nullable disable warnings
using System;
using System.Collections.Generic;
using System.Globalization;

namespace RiftAssistant.Model;

internal sealed class Quests
{
	private readonly Dictionary<uint, SnoQuest> all = new Dictionary<uint, SnoQuest>(500);

	public IEnumerable<SnoQuest> All => all.Values;

	public SnoQuest? GetQuest(uint sno)
	{
		all.TryGetValue(sno, out var value);
		return value;
	}

	internal Quests()
	{
		Type typeFromHandle = typeof(StringListSnoEnum);
		string[] lines = SnoResourceHelper.GetQuests().Split('\n');
		int lineIndex = 0;
		while (lineIndex < lines.Length)
		{
			string line = lines[lineIndex];
			lineIndex++;
			if (line.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture) || string.IsNullOrEmpty(line))
			{
				continue;
			}
			if (line.EndsWith("\r"))
			{
				line = line.Substring(0, line.Length - 1);
			}
			string[] columns = line.Split('\t');
			string code = columns[0];
			uint questSno = uint.Parse(columns[1], CultureInfo.InvariantCulture);
			uint stringListSno = uint.Parse(columns[2], CultureInfo.InvariantCulture);
			if (!Enum.IsDefined(typeFromHandle, stringListSno))
			{
				continue;
			}
			StringListSnoEnum snoEnum = (StringListSnoEnum)stringListSno;
			int actNumber = int.Parse(columns[3], CultureInfo.InvariantCulture);
			string? nameLocalized = SnoData.Strings.GetStringByCode(snoEnum, "Name");
			string? descriptionLocalized = SnoData.Strings.GetStringByCode(snoEnum, "Description");
			string? unassignedTitleLocalized = SnoData.Strings.GetStringByCode(snoEnum, "UnassignedStepBNetTitle");
			string? nameEnglish = SnoData.Strings.GetStringByCodeEnglish(snoEnum, "Name");
			string? descriptionEnglish = SnoData.Strings.GetStringByCodeEnglish(snoEnum, "Description");
			string? unassignedTitleEnglish = SnoData.Strings.GetStringByCodeEnglish(snoEnum, "UnassignedStepBNetTitle");
			QuestType questType = (QuestType)Enum.Parse(typeof(QuestType), columns[5], ignoreCase: true);
			QuestEventType questEventType = (QuestEventType)Enum.Parse(typeof(QuestEventType), columns[6], ignoreCase: true);
			int stepCount = int.Parse(columns[7]);
			int unassignedStepId = int.Parse(columns[8]);
			BountyAct bountyAct = BountyAct.None;
			BountyType bountyType = BountyType.None;
			SnoArea? bountySnoArea = null;
			if (questType == QuestType.Bounty)
			{
				columns = lines[lineIndex].Split('\t');
				lineIndex++;
				bountyAct = (BountyAct)Enum.Parse(typeof(BountyAct), columns[0], ignoreCase: true);
				bountyType = (BountyType)Enum.Parse(typeof(BountyType), columns[1], ignoreCase: true);
				bountySnoArea = SnoData.Areas.GetSnoArea(uint.Parse(columns[2], CultureInfo.InvariantCulture));
				lineIndex++;
			}
			SnoAct? snoAct = ((actNumber > 0) ? SnoData.Areas.AllActs[actNumber - 1] : null);
			SnoQuest snoQuest = new SnoQuest(code, questSno, snoAct, nameLocalized, nameEnglish, descriptionLocalized, descriptionEnglish, questType, questEventType, unassignedStepId, unassignedTitleLocalized, unassignedTitleEnglish, bountyAct, bountyType, bountySnoArea);
			if (snoAct != null)
			{
				if (snoQuest.Type == QuestType.MainQuest)
				{
					snoAct.MainQuests.Add(snoQuest);
				}
				else if (snoQuest.Type == QuestType.Bounty)
				{
					snoAct.Bounties.Add(snoQuest);
				}
			}
			for (int i = 0; i < stepCount; i++)
			{
				line = lines[lineIndex];
				lineIndex++;
				if (!line.StartsWith("//", ignoreCase: false, CultureInfo.InvariantCulture) && !string.IsNullOrEmpty(line))
				{
					columns = line.Split('\t');
					uint stepId = uint.Parse(columns[1]);
					string? stepSplashLocalized = SnoData.Strings.GetStringByCode(snoEnum, "Step" + stepId.ToString("D", CultureInfo.InvariantCulture) + "Splash");
					string? stepSplashEnglish = SnoData.Strings.GetStringByCodeEnglish(snoEnum, "Step" + stepId.ToString("D", CultureInfo.InvariantCulture) + "Splash");
					string? stepTitleLocalized = SnoData.Strings.GetStringByCode(snoEnum, "Step" + stepId.ToString("D", CultureInfo.InvariantCulture) + "BNetTitle");
					string? stepTitleEnglish = SnoData.Strings.GetStringByCodeEnglish(snoEnum, "Step" + stepId.ToString("D", CultureInfo.InvariantCulture) + "BNetTitle");
					string? stepTextLocalized = SnoData.Strings.GetStringByCode(snoEnum, "Step" + stepId.ToString("D", CultureInfo.InvariantCulture) + "BNetText");
					string? stepTextEnglish = SnoData.Strings.GetStringByCodeEnglish(snoEnum, "Step" + stepId.ToString("D", CultureInfo.InvariantCulture) + "BNetText");
					snoQuest.AddStep(new SnoQuestStep(snoQuest, stepId, stepSplashLocalized, stepSplashEnglish, stepTitleLocalized, stepTitleEnglish, stepTextLocalized, stepTextEnglish));
				}
			}
			all.Add(questSno, snoQuest);
		}
	}
}
