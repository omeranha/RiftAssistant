using System;
using System.Collections.Generic;

namespace RiftAssistant.Engine;

internal class QuestManager
{
	private readonly Allocator allocator = new Allocator(512, "rQuestAllocator");

	private r_Quest[] quests = null!;

	private readonly Dictionary<uint, Quest> questsByKey = new Dictionary<uint, Quest>();

	public readonly Dictionary<uint, Quest> Quests = new Dictionary<uint, Quest>();

	public readonly Dictionary<uint, Quest> Bounties = new Dictionary<uint, Quest>();

	internal void Refresh()
	{
		Quests.Clear();
		Bounties.Clear();
		allocator.Snapshot(CoreCollector.D3Memory.QuestManagerAddress);
		int totalElementCount = allocator.GetTotalElementCount();
		if (totalElementCount <= 0) {
			return;
		}
		if (quests == null || quests.Length != totalElementCount) {
			quests = new r_Quest[totalElementCount];
		}
		int writeIndex = 0;
		for (int i = 0; i < allocator.RawBlocks.Count; i++) {
			r_Block rawBlock = allocator.RawBlocks[i];
			if (rawBlock.ElementCount > 0) {
				GameWindowManager.ReadIntoArray(rawBlock.ArrayStart, quests, writeIndex, rawBlock.ElementCount);
			}
			writeIndex += rawBlock.ElementCount;
		}
		for (int j = 0; j < totalElementCount; j++) {
			ReadQuest(ref quests[j]);
		}
	}

	internal void Clear()
	{
		Quests.Clear();
		Bounties.Clear();
		questsByKey.Clear();
	}

	private void ReadQuest(ref r_Quest rawQuest)
	{
		uint questSno = rawQuest.Sno;
		if (questSno == uint.MaxValue) {
			return;
		}
		SnoQuest? quest = SnoData.Quests.GetQuest(questSno);
		if (quest == null) {
			return;
		}
		try {
			Quest? trackedQuest = questsByKey.GetValueOrDefault(questSno);
			if (trackedQuest == null) {
				trackedQuest = new Quest(quest);
				questsByKey[questSno] = trackedQuest;
			}
			trackedQuest.CreatedOn = rawQuest.createdOn;
			trackedQuest.QuestStepId = rawQuest.questStepId;
			trackedQuest.QuestStep = quest.GetStep(rawQuest.questStepId);
			trackedQuest.State = (QuestState)rawQuest.State;
			trackedQuest.Progress = rawQuest.progress;
			trackedQuest.Counter = rawQuest.counter;
			switch (trackedQuest.State) {
				case QuestState.none:
					trackedQuest.CompletedOn.Reset();
					trackedQuest.StartedOn.Reset();
					break;
				case QuestState.started:
					trackedQuest.CompletedOn.Reset();
					trackedQuest.StartedOn.Start();
					break;
				case QuestState.completed:
					trackedQuest.CompletedOn.Start();
					break;
			}
			Quests[questSno] = trackedQuest;
			if (quest.Type == QuestType.Bounty) {
				Bounties[questSno] = trackedQuest;
			}
		} catch (Exception) {
		}
	}

}
