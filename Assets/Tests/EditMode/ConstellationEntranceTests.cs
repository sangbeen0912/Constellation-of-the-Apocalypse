using System.Linq;
using Apocalypse;
using NUnit.Framework;
using UnityEngine;
public class ConstellationEntranceTests
{
    [Test] public void EveryConstellationHasUniqueProclamationAndOnlyExplicitFactionsHaveCrests()
    {
        var c=GameData.LoadContent();Assert.AreEqual(20,c.entrances.Count);
        Assert.AreEqual(20,c.entrances.Select(e=>e.id).Distinct().Count());Assert.AreEqual(20,c.entrances.Select(e=>e.emphasis).Distinct().Count());
        foreach(var star in c.constellations)
        {
            var e=c.entrances.Single(x=>x.id==star.id);Assert.IsNotEmpty(e.phrase);Assert.IsNotEmpty(e.emphasis);
            if(star.affiliation=="올림포스")Assert.AreEqual("olympus",e.crest);
            else if(star.affiliation=="외우주")Assert.AreEqual("cosmos",e.crest);
            else if(star.affiliation=="아발론")Assert.AreEqual("avalon",e.crest);
            else Assert.AreEqual(-1,EntranceSequence.CrestIndex(e.crest),star.id);
        }
        Assert.AreEqual(-1,EntranceSequence.CrestIndex(c.entrances.Single(e=>e.id=="yi").crest),"설화급 역사 인물에도 문장을 강제하지 않습니다.");
    }
    [TestCase(true)] [TestCase(false)] public void SequenceHasCorrectOrderAndSkipsMissingCrestWithoutExtraDelay(bool crest)
    {
        var t=GameData.LoadBalance().entrance;Assert.AreEqual(4,t.Total,.001f);
        Assert.AreEqual(EntranceStage.Blackout,EntranceSequence.Stage(t,crest,0));
        Assert.AreEqual(crest?EntranceStage.Crest:EntranceStage.Proclamation,EntranceSequence.Stage(t,crest,t.Blackout+.01f));
        Assert.AreEqual(EntranceStage.Proclamation,EntranceSequence.Stage(t,crest,EntranceSequence.PhraseStart(t,crest)+.01f));
        Assert.AreEqual(EntranceStage.Story,EntranceSequence.Stage(t,crest,t.Total-t.Story+.01f));
    }
    [Test] public void SchedulingHasNoForewarningAndInteractiveLockedEncounterWaitsForPresentation()
    {
        var g=GameEngine.New(314,GameData.LoadBalance(),GameData.LoadContent());bool rolled=false;
        for(int day=2;day<100&&!rolled;day++){g.S.day=day;int logs=g.S.logs.Count;rolled=g.RollConstellation();Assert.AreEqual(logs,g.S.logs.Count,"예정 추첨은 화면에 성좌 예고를 남기지 않습니다.");}
        Assert.IsTrue(rolled);g.InteractiveConstellations=true;g.S.phase=Phase.Running;g.S.controlLocked=true;g.S.avatar.sanity=29;
        string id=g.S.scheduledConstellation;double hours=g.S.hours;int money=g.S.divinity;uint rng=g.S.rng;
        Assert.IsTrue(g.EncounterConstellation());Assert.AreEqual(Phase.Event,g.S.phase);Assert.IsFalse(g.S.permanent.unlocked.Contains(id));
        Assert.AreEqual(hours,g.S.hours);Assert.AreEqual(money,g.S.divinity);Assert.AreEqual(rng,g.S.rng);
        Assert.IsFalse(g.S.pending.entranceSeen);g.S.pending.entranceSeen=true;
        var copy=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(g.S));Assert.IsTrue(copy.pending.entranceSeen);Assert.IsFalse(copy.permanent.unlocked.Contains(id));
        Assert.IsTrue(g.Resolve(g.S.pending.id,0));Assert.IsTrue(g.S.permanent.unlocked.Contains(id));Assert.IsFalse(g.EncounterConstellation());
    }
}
