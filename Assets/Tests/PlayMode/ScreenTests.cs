using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Apocalypse;

public class ScreenTests
{
    [UnityTest] public IEnumerator ShelterCombinesFourFacilityTabsTreatmentAndInlineDeparture()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ApocalypsePrep-"+System.Guid.NewGuid().ToString("N"));
        var root=new GameObject("Preparation test");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;
        app.BeginNew(321);if(app.Game.S.avatar==null)app.Game.Select(app.Game.S.candidates[0].id);app.Game.S.avatar.personality=Temperament.Brave;app.Navigate("쉘터");yield return null;
        var labels=root.GetComponentsInChildren<Button>().Select(b=>b.GetComponentInChildren<Text>().text).ToArray();
        CollectionAssert.AreEquivalent(ArtCatalog.FacilityNames,root.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Facility tab ")).Select(b=>b.GetComponentInChildren<Text>().text));
        Assert.IsTrue(labels.Contains("탐사")&&labels.Contains("공략")&&labels.Contains("체력 회복 실행"));Assert.IsFalse(labels.Contains("진행"));
        app.Game.S.day=2;app.Game.S.activeRift=0;app.Game.S.demons[0].progress=23;app.Game.S.demons[1].remaining=8;app.Game.S.demons[2].remaining=12;
        app.Game.S.totalSeals=99;app.Navigate("전투준비");yield return null;Canvas.ForceUpdateCanvases();
        var texts=root.GetComponentsInChildren<Text>().Select(t=>t.text).ToArray();
        Assert.IsTrue(texts.Any(t=>t.Contains("봉쇄 돌파 23 / 50")));Assert.IsTrue(texts.Any(t=>t.Contains("악마 봉인 2 / 7")));Assert.IsTrue(texts.Any(t=>t.Contains("체력 200% · 공격력 140%")));
        Assert.IsFalse(texts.Any(t=>t.Contains("일반 +1점")||t.Contains("50점 이후")));
        Assert.AreEqual(7,root.GetComponentsInChildren<SealGlyph>().Length);
        Assert.IsTrue(root.GetComponentsInChildren<RectTransform>().Any(r=>r.name=="Departure workspace"));
        Assert.IsFalse(root.GetComponentsInChildren<Button>().Any(b=>b.GetComponentInChildren<Text>().text=="침수된 지하철역"),"목적지는 탐사를 누른 뒤 표시합니다.");
        var main=root.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Main");
        foreach(string label in new[]{"탐사","공략","탐사 출발"})
        {
            var button=root.GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>().text==label);
            var corners=new Vector3[4];button.GetComponent<RectTransform>().GetWorldCorners(corners);
            foreach(var corner in corners)
            {
                var local=main.InverseTransformPoint(corner);
                Assert.That(local.x,Is.InRange(main.rect.xMin-1,main.rect.xMax+1));Assert.That(local.y,Is.InRange(main.rect.yMin-1,main.rect.yMax+1));
            }
        }
        root.GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>().text=="공략").onClick.Invoke();yield return null;
        Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("봉쇄 돌파 23 / 50")));
        app.enabled=false; // Test the departure action independently of real-time simulation ticks.
        root.GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>().text=="공략 출발").onClick.Invoke();yield return null;
        Assert.AreEqual(Goal.Rift,app.Game.S.goal);Assert.IsTrue(app.Game.S.phase==Phase.Running||app.Game.S.phase==Phase.Event);
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
    [UnityTest] public IEnumerator AllConstellationsUseTheSameWholeIllustrationInEventAndOwnedCodex()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ApocalypseArt-"+System.Guid.NewGuid().ToString("N"));
        var root=new GameObject("Illustration test");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;
        app.BeginNew(95);if(app.Game.S.avatar==null)app.Game.Select(app.Game.S.candidates[0].id);
        foreach(string id in ArtCatalog.ConstellationIds)
        {
            var definition=app.Game.Content.Find(id);
            app.Game.S.phase=Phase.Event;
            app.Game.S.pending=new ChoiceEvent{id="art-"+id,constellationId=id,entranceSeen=true,title=definition.title,body=definition.story,choices=new[]{"이야기 확인 · 영구 해금"}};
            app.Render();yield return null;Canvas.ForceUpdateCanvases();
            var eventArt=root.GetComponentsInChildren<RawImage>().Single(x=>x.texture==ArtCatalog.Constellation(id));
            AssertWholeImage(eventArt);
            Assert.AreEqual(1,ConstellationArtLease.ResidentCount);
            root.GetComponentsInChildren<Button>().Single(x=>x.GetComponentInChildren<Text>().text=="이야기 확인 · 영구 해금").onClick.Invoke();
            app.Game.S.phase=Phase.Morning;app.Navigate("성좌 도감");yield return null;
            Assert.IsTrue(app.Game.S.permanent.unlocked.Contains(id));
            while(!root.GetComponentsInChildren<Button>().Any(x=>x.GetComponentInChildren<Text>().text==CodexIndex.DisplayName(definition)))
            {root.GetComponentsInChildren<Button>().Single(x=>x.GetComponentInChildren<Text>().text=="다음 페이지").onClick.Invoke();yield return null;}
            root.GetComponentsInChildren<Button>().Single(x=>x.GetComponentInChildren<Text>().text==CodexIndex.DisplayName(definition)).onClick.Invoke();
            yield return null;Canvas.ForceUpdateCanvases();
            var codexArt=root.GetComponentsInChildren<RawImage>().Single(x=>x.texture==ArtCatalog.Constellation(id));
            AssertWholeImage(codexArt);
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(x=>x.text==definition.ability));
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(x=>x.text==definition.description));
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(x=>x.text==definition.story));
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(x=>x.text=="소속  "+definition.affiliation));
            app.Codex.Back();
        }
        app.Navigate("쉘터");yield return null;
        Assert.AreEqual(0,ConstellationArtLease.ResidentCount,"성좌 화면을 닫으면 큰 그림 메모리를 반환합니다.");
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
    static void AssertWholeImage(RawImage image)
    {
        Assert.AreEqual(AspectRatioFitter.AspectMode.FitInParent,image.GetComponent<AspectRatioFitter>().aspectMode);
        var frame=(RectTransform)image.transform.parent;
        Assert.LessOrEqual(image.rectTransform.rect.width,frame.rect.width+1);
        Assert.LessOrEqual(image.rectTransform.rect.height,frame.rect.height+1);
        Assert.AreEqual(image.texture.width/(float)image.texture.height,image.rectTransform.rect.width/image.rectTransform.rect.height,.01f);
        Assert.AreEqual(new Rect(0,0,1,1),image.uvRect,"전체 그림을 표시해야 합니다.");
    }
    [UnityTest] public IEnumerator CodexUsesOwnedScrollableCatalogueAndPersistentFullArtDetail()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ApocalypseCodex-"+System.Guid.NewGuid().ToString("N"));
        var root=new GameObject("Codex test");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;
        app.BeginNew(77);app.Game.S.permanent.unlocked.Add("sejong");app.Navigate("성좌 도감");yield return null;
        var texts=root.GetComponentsInChildren<Text>().Select(x=>x.text).ToArray();
        Assert.IsFalse(texts.Any(x=>x.Contains("매일 독립")||x.Contains("40%")||x.Contains("제우스")));
        string label=CodexIndex.DisplayName(app.Game.Content.Find("sejong"));
        root.GetComponentsInChildren<Button>().Single(x=>x.GetComponentInChildren<Text>().text==label).onClick.Invoke();yield return null;
        Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(x=>x.text.Contains("소속")));
        var art=root.GetComponentsInChildren<RawImage>().Single(x=>x.texture==ArtCatalog.Constellation("sejong"));AssertWholeImage(art);
        Assert.Greater(((RectTransform)art.transform.parent).rect.height,200);
        Assert.IsNotNull(root.GetComponentsInChildren<Button>().Single(x=>x.GetComponentInChildren<Text>().text==label),"상세 옆에 목록을 유지합니다.");
        Assert.IsFalse(root.GetComponentsInChildren<Button>().Any(x=>x.GetComponentInChildren<Text>().text=="도감으로"));
        var toggle=root.GetComponentsInChildren<Button>().First(x=>x.GetComponentInChildren<Text>().text.StartsWith("− ")&&x.interactable);toggle.onClick.Invoke();yield return null;
        Assert.IsFalse(root.GetComponentsInChildren<Button>().Any(x=>x.GetComponentInChildren<Text>().text==label));
        app.Game.S.permanent.unlocked=app.Game.Content.constellations.Select(x=>x.id).ToList();app.Codex.Toggle(0);app.Render();yield return null;Canvas.ForceUpdateCanvases();
        var entries=root.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Codex entries viewport").GetComponent<ScrollRect>();
        Assert.IsNotNull(entries);Assert.Greater(entries.content.rect.height,entries.viewport.rect.height);
        var expected=app.Game.Content.constellations.Select(CodexIndex.DisplayName).ToArray();
        CollectionAssert.IsSubsetOf(expected,root.GetComponentsInChildren<Button>().Select(b=>b.GetComponentInChildren<Text>().text).ToArray());
        entries.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();
        root.GetComponentsInChildren<Button>().Single(x=>x.GetComponentInChildren<Text>().text==CodexIndex.DisplayName(app.Game.Content.Find("yog"))).onClick.Invoke();yield return null;
        entries=root.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Codex entries viewport").GetComponent<ScrollRect>();
        Assert.AreEqual(0,entries.verticalNormalizedPosition,.01f,"선택 후 목록의 읽던 위치가 유지되어야 합니다.");
        foreach(var target in new[]{"napoleon","yog"})
        {
            root.GetComponentsInChildren<Button>().Single(x=>x.GetComponentInChildren<Text>().text==CodexIndex.DisplayName(app.Game.Content.Find(target))).onClick.Invoke();yield return null;
            Assert.AreEqual(target,app.Codex.SelectedId);Assert.IsNotNull(root.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Codex catalogue"));
            Assert.AreEqual(1,ConstellationArtLease.ResidentCount);
        }
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
    [UnityTest] public IEnumerator PersonnelHasStableIconsStatsAndFacilitiesHaveBackgrounds()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ApocalypsePersonnel-"+System.Guid.NewGuid().ToString("N"));
        var root=new GameObject("Personnel test");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;app.BeginNew(67);if(app.Game.S.avatar==null)app.Game.Select(app.Game.S.candidates[0].id);
        foreach(string tab in ArtCatalog.FacilityNames)
        {
            app.Navigate(tab);yield return null;Assert.IsTrue(root.GetComponentsInChildren<RawImage>().Any(x=>x.texture==ArtCatalog.Environment(System.Array.IndexOf(ArtCatalog.FacilityNames,tab))));
            foreach(var image in root.GetComponentsInChildren<RawImage>().Where(x=>x.texture.width>480))
                Assert.NotNull(image.GetComponent<AspectRatioFitter>(),"시설 아트 비율을 유지해야 합니다.");
        }
        foreach(var c in app.Game.S.candidates.Append(app.Game.S.avatar))
        {
            var card=root.GetComponentsInChildren<RectTransform>().First(x=>x.name=="Personnel "+c.id);
            Assert.IsTrue(card.GetComponentsInChildren<Text>().Any(x=>x.text.Contains(c.name)));
            Assert.IsTrue(card.GetComponentsInChildren<Text>().Any(x=>x.text.Contains("공격력 "+c.Attack)));
            Assert.AreSame(ArtCatalog.Portrait(c.name),card.GetComponentInChildren<RawImage>().texture);
            var portrait=card.GetComponentInChildren<RawImage>();
            Assert.Greater(portrait.texture.width,128);
            Assert.AreEqual(AspectRatioFitter.AspectMode.FitInParent,portrait.GetComponent<AspectRatioFitter>().aspectMode);
        }
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
    [UnityTest] public IEnumerator StartupShowsArtworkAndBlinkingPromptBeforeTheMenu()
    {
        string temp = System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ApocalypseSplash-"+System.Guid.NewGuid().ToString("N"));
        var root = new GameObject("Splash test");
        var app = root.AddComponent<GameApp>();
        app.saveDirectoryOverride = temp;
        yield return null;

        var images = root.GetComponentsInChildren<RawImage>();
        CollectionAssert.AreEquivalent(new[] { "crimson-rift-v1", "celestial-wordmark-v1" }, images.Select(i => i.texture.name));
        var cue = root.GetComponentsInChildren<Text>().Single();
        Assert.AreEqual("Enter 또는 Space를 눌러 시작", cue.text);
        var pulse = cue.GetComponent<CanvasGroup>();
        float dimmest = pulse.alpha, brightest = pulse.alpha;
        float until = Time.realtimeSinceStartup + 1.8f;
        while (Time.realtimeSinceStartup < until)
        {
            yield return null;
            dimmest = Mathf.Min(dimmest, pulse.alpha);
            brightest = Mathf.Max(brightest, pulse.alpha);
        }
        Assert.Less(dimmest, .24f);
        Assert.Greater(brightest, .85f);

        var advance = root.GetComponentsInChildren<Button>().Single();
        Assert.AreEqual("Splash continue", advance.name);
        Canvas.ForceUpdateCanvases();
        var pointer = new PointerEventData(EventSystem.current) { position = new Vector2(Screen.width * .5f, Screen.height * .5f) };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer,hits);
        Assert.AreSame(advance, hits.First().gameObject.GetComponentInParent<Button>());
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
        yield return null;
        Assert.IsNull(app.Game);
        Assert.IsFalse(app.Saves.Exists);
        var empty=root.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Saved progress");
        Assert.IsEmpty(empty.GetComponentsInChildren<Text>());
        Assert.IsEmpty(root.GetComponentsInChildren<RawImage>(),"진행 정보 메뉴에는 폐허 배경을 다시 표시하지 않습니다.");
        Assert.AreEqual("Button 새로 시작",root.GetComponentsInChildren<Button>().Single().name);
        Assert.IsFalse(root.GetComponentsInChildren<RectTransform>().Any(r => r.name == "Steel masthead" || r.name == "New game warning"));

        UnityEngine.Object.Destroy(root);
        yield return null;
        System.IO.Directory.Delete(temp,true);
    }

    [UnityTest] public IEnumerator SavedProgressCardShowsDiskSnapshotAndKeepsNewGameBelowIt()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"MenuSummary-"+System.Guid.NewGuid().ToString("N"));
        var root=new GameObject("Menu summary");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;
        app.BeginNew(991);app.enabled=false;app.Game.S.day=12;app.Game.S.hours=7;app.Game.S.demons[0].remaining=5;app.Game.S.permanent.unlocked.Add("sejong");
        Assert.IsTrue(app.Saves.Write(app.Game.S));string before=System.IO.File.ReadAllText(app.Saves.PathName);
        root.GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>().text=="타이틀").onClick.Invoke();yield return null;yield return null;
        Canvas.ForceUpdateCanvases();var card=root.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="Saved progress");
        var labels=card.GetComponentsInChildren<Text>().Select(t=>t.text).ToArray();
        Assert.IsTrue(labels.Any(t=>t.Contains("DAY 12")&&t.Contains("16:00")));
        Assert.Contains("악마 봉인  1 / 7",labels);Assert.Contains("획득 성좌  1 / 20",labels);
        var start=root.GetComponentsInChildren<Button>().Single(b=>b.GetComponentInChildren<Text>().text=="새로 시작");
        var corners=new Vector3[4];card.GetWorldCorners(corners);float bottom=corners[0].y;
        start.GetComponent<RectTransform>().GetWorldCorners(corners);Assert.Less(corners[2].y,bottom,"새로 시작은 정보 카드 아래에 간격을 두어야 합니다.");
        Assert.AreSame(card.gameObject,EventSystem.current.currentSelectedGameObject);
        Assert.AreEqual(before,System.IO.File.ReadAllText(app.Saves.PathName));
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
    [UnityTest] public IEnumerator CanvasButtonsAndSelectionAreConnected()
    {
        string temp=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"ApocalypsePlay-"+System.Guid.NewGuid().ToString("N"));
        var root=new GameObject("PlayMode app");var app=root.AddComponent<GameApp>();app.saveDirectoryOverride=temp;yield return null;
        Assert.AreEqual(new Vector2(1920,1080),root.GetComponentInChildren<CanvasScaler>().referenceResolution);
        root.GetComponentsInChildren<Button>().Single(b=>b.name=="Splash continue").onClick.Invoke();yield return null;
        Assert.IsTrue(root.GetComponentsInChildren<Button>().Any(x=>x.GetComponentInChildren<Text>().text=="새로 시작"));
        // A distinct test save location is used by persistence tests; avoid writing a user's slot here.
        app.BeginNew(321);yield return null;
        Assert.IsEmpty(app.Game.S.candidates);Assert.IsFalse(root.GetComponentsInChildren<Button>().Any(x=>x.GetComponentInChildren<Text>().text=="계약한다"));
        Assert.AreEqual(Species.Human,app.Game.S.avatar.species);yield return null;
        Assert.NotNull(app.Game.S.avatar);Assert.AreEqual(Phase.Morning,app.Game.S.phase);
        Canvas.ForceUpdateCanvases();
        var footer=root.GetComponentsInChildren<RectTransform>().First(x=>x.name=="Footer");
        Assert.Greater(footer.GetChild(0).GetComponent<RectTransform>().rect.width,footer.rect.width*.8f,"속도 버튼 영역은 하단 너비를 사용해야 합니다.");
        foreach(var meterText in root.GetComponentsInChildren<Text>().Where(x=>x.text.StartsWith("체력  ")||x.text.StartsWith("정신력  ")||x.text.StartsWith("허기  ")))
            Assert.GreaterOrEqual(meterText.rectTransform.rect.width+1,meterText.preferredWidth,"상태 수치 전체가 읽혀야 합니다: "+meterText.text);
        foreach(int sanity in new[]{0,9,30,96,100})
        {
            app.Game.S.avatar.sanity=sanity;app.Render();yield return null;Canvas.ForceUpdateCanvases();
            var meter=root.GetComponentsInChildren<Text>().First(x=>x.text.StartsWith("정신력  "));
            Assert.AreEqual(HorizontalWrapMode.Overflow,meter.horizontalOverflow);
            Assert.GreaterOrEqual(meter.rectTransform.rect.width+1,meter.preferredWidth);
        }
        app.Game.S.avatar.sanity=100;
        app.Navigate("전투준비");yield return null;
        var start=root.GetComponentsInChildren<Button>().First(x=>x.GetComponentInChildren<Text>().text=="탐사");start.onClick.Invoke();yield return null;
        Assert.AreEqual(Phase.Morning,app.Game.S.phase,"탐사는 목적지 UI에서 출발을 확정합니다.");
        root.GetComponentsInChildren<Button>().Single(x=>x.GetComponentInChildren<Text>().text=="탐사 출발").onClick.Invoke();yield return null;
        Assert.IsTrue(app.Game.S.phase==Phase.Running||app.Game.S.phase==Phase.Event);
        Assert.IsTrue(app.LoadGame());Assert.NotNull(app.Game.S.avatar);
        UnityEngine.Object.Destroy(root);yield return null;System.IO.Directory.Delete(temp,true);
    }
}
