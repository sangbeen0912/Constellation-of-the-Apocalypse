using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Apocalypse
{
    public sealed partial class GameApp
    {
        RectTransform entranceLayer,entranceCrest;
        Image entranceShade;
        Image entranceCrestMask;
        Sprite entranceMaskSprite;
        CanvasGroup entranceCrestWords,entranceWords;
        Texture2D entranceAtlas;
        string entranceEventId;
        float entranceSeconds;
        bool entranceShowingStory,entranceChimed;
        EntranceCue entranceCue;
        readonly List<Selectable> entranceControls=new List<Selectable>(48);
        readonly List<AudioSource> entranceAmbient=new List<AudioSource>(8);
        readonly List<float> entranceAmbientVolumes=new List<float>(8);
        AudioSource entranceDrone,entranceBell;
        AudioClip entranceDroneClip,entranceBellClip;
        readonly List<CanvasGroup> entranceStars=new List<CanvasGroup>(12);
        public bool OmenVisible { get { return !title&&Game!=null&&Game.S.phase==Phase.Event&&Game.S.pending!=null&&
            !string.IsNullOrEmpty(Game.S.pending.constellationId)&&!Game.S.pending.entranceSeen; } }
        public EntranceStage CurrentEntranceStage { get { return !OmenVisible?EntranceStage.None:EntranceSequence.Stage(EntranceTiming,HasEntranceCrest,entranceSeconds); } }
        EntranceConfig EntranceTiming { get { return balance.entrance??(balance.entrance=new EntranceConfig()); } }
        bool HasEntranceCrest { get { return entranceCue!=null&&EntranceSequence.CrestIndex(entranceCue.crest)>=0; } }
        void LockEntranceControls()
        {
            entranceControls.Clear();canvas.GetComponentsInChildren(false,entranceControls);
            foreach(var control in entranceControls)control.interactable=control.transform.IsChildOf(entranceLayer);
        }
        void RenderOmen(Transform parent)
        {
            if(!OmenVisible){ReleaseOmen();return;}
            if(entranceLayer!=null&&entranceEventId==Game.S.pending.id)return;
            ReleaseOmen();entranceEventId=Game.S.pending.id;
            var c=content.Find(Game.S.pending.constellationId);
            entranceCue=content.entrances.FirstOrDefault(x=>x.id==c.id);
            entranceLayer=Box(canvas.transform,"Constellation entrance",Vector2.zero,Vector2.one,Color.clear);
            entranceShade=entranceLayer.GetComponent<Image>();entranceShade.color=Color.clear;
            entranceLayer.gameObject.AddComponent<EntranceSkipPointer>().clicked=CloseOmen;
            Color light=entranceCue!=null&&entranceCue.crest=="cosmos"?new Color(.62f,.72f,.91f):
                entranceCue!=null&&entranceCue.crest=="avalon"?new Color(.74f,.84f,.91f):gold;
            for(int i=0;i<12;i++)
            {
                float x=.12f+(i%6)*.15f,y=.12f+(i/6)*.74f+(i%3)*.017f;
                var star=Positioned(entranceLayer,"·",new Vector2(x,y),new Vector2(x+.025f,y+.04f),24,light);
                star.raycastTarget=false;var group=star.gameObject.AddComponent<CanvasGroup>();group.alpha=0;entranceStars.Add(group);
            }
            var crestFrame=Box(entranceLayer,"Affiliation crest",new Vector2(.39f,.49f),new Vector2(.61f,.87f),Color.clear);
            crestFrame.GetComponent<Image>().raycastTarget=false;
            entranceCrestWords=crestFrame.gameObject.AddComponent<CanvasGroup>();entranceCrestWords.alpha=0;
            if(HasEntranceCrest)
            {
                entranceAtlas=Resources.Load<Texture2D>("Art/Environments/constellation-crests-v1");
                var trace=new GameObject("Faction crest trace",typeof(RectTransform),typeof(Image),typeof(Mask),typeof(AspectRatioFitter));trace.transform.SetParent(crestFrame,false);
                entranceMaskSprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),new Vector2(.5f,.5f));
                entranceCrestMask=trace.GetComponent<Image>();entranceCrestMask.sprite=entranceMaskSprite;entranceCrestMask.type=Image.Type.Filled;
                entranceCrestMask.fillMethod=Image.FillMethod.Radial360;entranceCrestMask.fillOrigin=2;entranceCrestMask.fillClockwise=true;entranceCrestMask.fillAmount=0;entranceCrestMask.raycastTarget=false;
                trace.GetComponent<Mask>().showMaskGraphic=false;
                var fit=trace.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1;
                var go=new GameObject("Faction insignia",typeof(RectTransform),typeof(RawImage));go.transform.SetParent(trace.transform,false);
                var rect=go.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                var image=go.GetComponent<RawImage>();image.texture=entranceAtlas;image.raycastTarget=false;
                int index=EntranceSequence.CrestIndex(entranceCue.crest);image.uvRect=new Rect(index%2*.5f,1-(index/2+1)*.5f,.5f,.5f);
                entranceCrest=trace.GetComponent<RectTransform>();
                var affiliation=Positioned(crestFrame,c.affiliation,new Vector2(-.65f,-.2f),new Vector2(1.65f,0),24,light);
                affiliation.alignment=TextAnchor.MiddleCenter;affiliation.raycastTarget=false;
            }
            var words=Box(entranceLayer,"Entrance proclamation",new Vector2(.10f,HasEntranceCrest?.22f:.32f),new Vector2(.90f,HasEntranceCrest?.425f:.64f),Color.clear);
            words.GetComponent<Image>().raycastTarget=false;entranceWords=words.gameObject.AddComponent<CanvasGroup>();entranceWords.alpha=0;
            var phrase=Positioned(words,entranceCue==null?c.title:entranceCue.phrase,new Vector2(0,.51f),new Vector2(1,.99f),31,ink);
            phrase.alignment=TextAnchor.MiddleCenter;phrase.raycastTarget=false;
            var emphasis=Positioned(words,entranceCue==null?c.constellationName:entranceCue.emphasis,new Vector2(0,.02f),new Vector2(1,.50f),39,light);
            emphasis.alignment=TextAnchor.MiddleCenter;emphasis.fontStyle=FontStyle.Bold;emphasis.raycastTarget=false;
            var skip=PlacedButton(entranceLayer,"이야기로 넘기기",new Vector2(.75f,.055f),new Vector2(.955f,.135f),CloseOmen,true,true);
            foreach(var graphic in skip.GetComponentsInChildren<MaskableGraphic>())graphic.maskable=false;
            LockEntranceControls();if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(skip.gameObject);
            BeginEntranceAudio();
            Canvas.ForceUpdateCanvases();
        }
        bool UpdateOmen()
        {
            if(!OmenVisible){if(entranceLayer!=null){ReleaseOmen();Render();}return false;}
            if(entranceLayer==null||entranceEventId!=Game.S.pending.id)RenderOmen(canvas.transform);
            entranceSeconds+=Time.unscaledDeltaTime;
            var t=EntranceTiming;float phraseStart=EntranceSequence.PhraseStart(t,HasEntranceCrest);
            float storyStart=t.Total-t.Story;
            float reveal=Mathf.Clamp01((entranceSeconds-storyStart)/t.Story);
            entranceShade.color=new Color(.004f,.006f,.012f,Mathf.SmoothStep(0,1,Mathf.Clamp01(entranceSeconds/t.Blackout))*(1-reveal));
            entranceCrestWords.alpha=HasEntranceCrest?Mathf.Clamp01((entranceSeconds-t.Blackout)/t.Crest)*(1-reveal):0;
            if(entranceCrestMask!=null)entranceCrestMask.fillAmount=Mathf.Clamp01((entranceSeconds-t.Blackout)/t.Crest);
            if(entranceCrest!=null)entranceCrest.localScale=Vector3.one*Mathf.Lerp(.94f,1,Mathf.Clamp01((entranceSeconds-t.Blackout)/t.Crest));
            entranceWords.alpha=Mathf.Clamp01((entranceSeconds-phraseStart)/t.Phrase)*(1-reveal);
            for(int i=0;i<entranceStars.Count;i++)entranceStars[i].alpha=Mathf.Clamp01((entranceSeconds-t.Blackout)/.8f)*(.15f+.13f*Mathf.Sin(entranceSeconds*1.7f+i))*(1-reveal);
            float duck=Mathf.Max(1-Mathf.Clamp01(entranceSeconds/t.Blackout),reveal);
            for(int i=0;i<entranceAmbient.Count;i++)if(entranceAmbient[i]!=null)entranceAmbient[i].volume=entranceAmbientVolumes[i]*duck;
            if(entranceDrone!=null)entranceDrone.volume=.14f*Mathf.Clamp01(entranceSeconds/.5f)*(1-reveal);
            if(!entranceChimed&&entranceSeconds>=phraseStart){entranceChimed=true;if(entranceBell!=null)entranceBell.Play();}
            if(!entranceShowingStory&&entranceSeconds>=storyStart){entranceShowingStory=true;RefreshEncounter();LockEntranceControls();}
            if(entranceSeconds>=t.Total||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Escape))CloseOmen();
            return true;
        }
        void CloseOmen()
        {
            if(!OmenVisible||entranceEventId!=Game.S.pending.id)return;
            Game.S.pending.entranceSeen=true;Save();FlushSave();clock=0;
            ReleaseOmen();fieldContentKey=null;Render();
        }
        void ReleaseOmen()
        {
            for(int i=0;i<entranceAmbient.Count;i++)if(entranceAmbient[i]!=null)entranceAmbient[i].volume=entranceAmbientVolumes[i];
            entranceAmbient.Clear();entranceAmbientVolumes.Clear();
            if(entranceLayer!=null){foreach(var image in entranceLayer.GetComponentsInChildren<RawImage>(true))image.texture=null;entranceLayer.gameObject.SetActive(false);Destroy(entranceLayer.gameObject);}
            entranceLayer=null;entranceCrest=null;entranceCrestWords=entranceWords=null;entranceStars.Clear();entranceControls.Clear();
            entranceCrestMask=null;if(entranceMaskSprite!=null){Destroy(entranceMaskSprite);entranceMaskSprite=null;}
            if(entranceAtlas!=null){Resources.UnloadAsset(entranceAtlas);entranceAtlas=null;}
            if(entranceDrone!=null){entranceDrone.Stop();Destroy(entranceDrone.gameObject);}if(entranceBell!=null){entranceBell.Stop();Destroy(entranceBell.gameObject);}
            if(entranceDroneClip!=null)Destroy(entranceDroneClip);if(entranceBellClip!=null)Destroy(entranceBellClip);
            entranceDrone=entranceBell=null;entranceDroneClip=entranceBellClip=null;entranceCue=null;entranceEventId=null;
            entranceSeconds=0;entranceShowingStory=entranceChimed=false;
        }
        void BeginEntranceAudio()
        {
            foreach(var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if(source.isPlaying){entranceAmbient.Add(source);entranceAmbientVolumes.Add(source.volume);}
            entranceDroneClip=CreateEntranceTone(false);entranceBellClip=CreateEntranceTone(true);
            entranceDrone=EntranceSource("Entrance low resonance",entranceDroneClip,true,0);entranceDrone.Play();
            entranceBell=EntranceSource("Entrance chime",entranceBellClip,false,.16f);
        }
        AudioSource EntranceSource(string name,AudioClip clip,bool loop,float volume)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);var source=go.AddComponent<AudioSource>();
            source.playOnAwake=false;source.loop=loop;source.clip=clip;source.volume=volume;source.spatialBlend=0;return source;
        }
        static AudioClip CreateEntranceTone(bool bell)
        {
            const int rate=22050;var samples=new float[rate];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                samples[i]=bell?(Mathf.Sin(t*2*Mathf.PI*330)+.35f*Mathf.Sin(t*2*Mathf.PI*495))*Mathf.Exp(-t*5)*Mathf.Min(1,t*50)*.4f:
                    (Mathf.Sin(t*2*Mathf.PI*55)+.3f*Mathf.Sin(t*2*Mathf.PI*110))*.35f;
            }
            var clip=AudioClip.Create(bell?"Constellation chime":"Constellation resonance",rate,1,rate,false);clip.SetData(samples,0);return clip;
        }
    }
}
