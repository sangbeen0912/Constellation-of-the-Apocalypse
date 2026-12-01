using System;
using System.Collections;
using System.Linq;
using Apocalypse;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
public class ConstellationEntranceScreenTests
{
    [UnityTest] public IEnumerator EndOfDayTransitReturnShowsActualEntranceWithoutStackingTravelModal()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"EntranceTransit-"+Guid.NewGuid().ToString("N"));
        var root=new GameObject("Entrance transit QA");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;app.BeginNew(805);app.enabled=false;
        var g=app.Game;g.S.day=2;g.S.phase=Phase.Running;g.S.goal=Goal.Explore;g.S.exploration.current=Area.Subway;
        g.S.avatar.hunger=g.S.avatar.sanity=100;g.S.food=1000;g.S.scheduledConstellation="zeus";g.S.hours=14;
        Assert.IsTrue(g.OfferTransit());app.Render();yield return null;
        root.GetComponentsInChildren<Button>().Single(b=>b.interactable&&b.GetComponentInChildren<Text>().text.StartsWith(g.S.pending.choices[1])).onClick.Invoke();
        Assert.IsTrue(app.OmenVisible);Assert.IsFalse(app.TransitWalkVisible);Assert.AreEqual(15,g.S.hours);
        Assert.AreEqual("이야기로 넘기기",Skip(root).GetComponentInChildren<Text>().text);
        Skip(root).onClick.Invoke();Assert.IsFalse(app.OmenVisible);Assert.IsFalse(g.S.permanent.unlocked.Contains("zeus"));
        root.GetComponentsInChildren<Button>().Single(b=>b.interactable&&b.GetComponentInChildren<Text>().text.StartsWith("이야기 확인")).onClick.Invoke();
        Assert.AreEqual(Phase.Report,g.S.phase);Assert.IsTrue(g.S.permanent.unlocked.Contains("zeus"));
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
    static void Encounter(GameApp app,string id,bool locked=false)
    {
        var g=app.Game;g.S.day=2;g.S.phase=Phase.Running;g.S.exploration.current=Area.Residence;g.S.hours=3.5;
        g.S.controlLocked=locked;g.S.avatar.hunger=100;g.S.avatar.sanity=locked?29:100;
        g.S.scheduledConstellation=id;Assert.IsTrue(g.EncounterConstellation());app.Render();
    }
    static Button Skip(GameObject root){return root.GetComponentsInChildren<Button>().Single(b=>b.interactable);}
    [UnityTest] public IEnumerator ActualEncounterShowsCrestThenWordsThenStoryWithoutSpendingOrUnlocking()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"EntranceStages-"+Guid.NewGuid().ToString("N"));
        var root=new GameObject("Entrance stage QA");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;app.BeginNew(802);
        Encounter(app,"zeus");var g=app.Game;double hours=g.S.hours;int money=g.S.divinity;uint rng=g.S.rng;string pending=g.S.pending.id;
        Assert.AreEqual("이야기로 넘기기",Skip(root).GetComponentInChildren<Text>().text);
        yield return new WaitForSecondsRealtime(.5f);
        Assert.AreEqual(EntranceStage.Crest,app.CurrentEntranceStage);
        var words=root.GetComponentsInChildren<CanvasGroup>().Single(x=>x.name=="Entrance proclamation");Assert.AreEqual(0,words.alpha);
        var trace=root.GetComponentsInChildren<Image>().Single(x=>x.name=="Faction crest trace");Assert.That(trace.fillAmount,Is.InRange(.01f,.99f));
        Assert.AreEqual(0,ConstellationArtLease.ResidentCount,"성좌 그림은 마지막 단계에만 공개합니다.");
        Assert.AreEqual(1,root.GetComponentsInChildren<RawImage>().Count(x=>x.texture!=null&&x.texture.name=="constellation-crests-v1"));
        yield return new WaitForSecondsRealtime(.85f);
        Assert.AreEqual(EntranceStage.Proclamation,app.CurrentEntranceStage);Assert.Greater(words.alpha,0);
        Assert.AreEqual(1,trace.fillAmount);
        Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(x=>x.text==g.Content.entrances.Single(e=>e.id=="zeus").emphasis));
        Assert.AreEqual(hours,g.S.hours);Assert.AreEqual(money,g.S.divinity);Assert.AreEqual(rng,g.S.rng);Assert.IsFalse(g.S.permanent.unlocked.Contains("zeus"));
        yield return new WaitForSecondsRealtime(2.05f);
        Assert.AreEqual(EntranceStage.Story,app.CurrentEntranceStage);Assert.AreEqual(1,ConstellationArtLease.ResidentCount);
        Assert.AreEqual("이야기로 넘기기",Skip(root).GetComponentInChildren<Text>().text,"마지막 전환 중에도 넘기기 버튼은 활성 상태를 유지합니다.");
        yield return new WaitForSecondsRealtime(.85f);app.enabled=false;
        Assert.IsFalse(app.OmenVisible);Assert.IsTrue(g.S.pending.entranceSeen);Assert.AreEqual(pending,g.S.pending.id);
        Assert.AreEqual(hours,g.S.hours);Assert.AreEqual(money,g.S.divinity);Assert.AreEqual(rng,g.S.rng);Assert.IsFalse(g.S.permanent.unlocked.Contains("zeus"));
        Assert.IsFalse(root.GetComponentsInChildren<AudioSource>().Any(x=>x.isPlaying));
        Assert.IsFalse(Resources.FindObjectsOfTypeAll<Texture2D>().Any(x=>x.name=="constellation-crests-v1"));
        root.GetComponentsInChildren<Button>().Single(b=>b.interactable&&b.GetComponentInChildren<Text>().text.StartsWith("이야기 확인")).onClick.Invoke();
        Assert.IsTrue(g.S.permanent.unlocked.Contains("zeus"));Assert.IsFalse(g.Resolve(pending,0));
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
    [UnityTest] public IEnumerator ReloadDuringEntranceCanRestartButCompletedSkipPersistsWithoutEarlyUnlock()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"EntranceReload-"+Guid.NewGuid().ToString("N"));
        var root=new GameObject("Entrance reload QA");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;app.BeginNew(803);
        var ambient=root.AddComponent<AudioSource>();var clip=AudioClip.Create("Ambient restore QA",2205,1,22050,false);ambient.clip=clip;ambient.loop=true;ambient.volume=.34f;ambient.Play();bool playing=ambient.isPlaying;
        Encounter(app,"yog");yield return new WaitForSecondsRealtime(.5f);Assert.IsTrue(app.Saves.Write(app.Game.S));
        if(playing)Assert.Less(ambient.volume,.01f);
        string id=app.Game.S.pending.id;uint rng=app.Game.S.rng;Assert.IsTrue(app.LoadGame());Assert.IsTrue(app.OmenVisible);
        yield return null;Skip(root).onClick.Invoke();Assert.IsTrue(app.Game.S.pending.entranceSeen);Assert.IsFalse(app.Game.S.permanent.unlocked.Contains("yog"));
        Assert.IsTrue(app.LoadGame());yield return null;app.enabled=false;
        Assert.IsFalse(app.OmenVisible);Assert.AreEqual(id,app.Game.S.pending.id);Assert.AreEqual(3.5,app.Game.S.hours);Assert.AreEqual(rng,app.Game.S.rng);
        Assert.AreEqual(.34f,ambient.volume,.001f);ambient.Stop();UnityEngine.Object.Destroy(clip);
        Assert.IsFalse(Resources.FindObjectsOfTypeAll<Texture2D>().Any(x=>x.name=="constellation-crests-v1"));
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
    [UnityTest] public IEnumerator HistoricalStarHasNoCrestAndLockedAvatarSeesEntranceBeforeAutomaticAcquisition()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"EntranceLocked-"+Guid.NewGuid().ToString("N"));
        var root=new GameObject("Entrance locked QA");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;app.BeginNew(804);
        Encounter(app,"yi",true);yield return new WaitForSecondsRealtime(.5f);
        Assert.AreEqual(EntranceStage.Proclamation,app.CurrentEntranceStage);Assert.IsFalse(app.Game.S.permanent.unlocked.Contains("yi"));
        Assert.IsFalse(root.GetComponentsInChildren<RawImage>().Any(x=>x.texture!=null&&x.texture.name=="constellation-crests-v1"));
        Skip(root).onClick.Invoke();float until=Time.realtimeSinceStartup+2;
        while(!app.Game.S.permanent.unlocked.Contains("yi")&&Time.realtimeSinceStartup<until)yield return null;
        Assert.IsTrue(app.Game.S.permanent.unlocked.Contains("yi"));Assert.AreEqual(1,app.Game.S.permanent.unlocked.Count(x=>x=="yi"));
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
}
