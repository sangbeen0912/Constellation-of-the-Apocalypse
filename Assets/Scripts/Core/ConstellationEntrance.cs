using System;
namespace Apocalypse
{
    [Serializable] public sealed class EntranceCue
    {
        public string id,crest,phrase,emphasis;
    }
    [Serializable] public sealed class EntranceConfig
    {
        public float blackout=.35f,crest=.8f,phrase=.55f,hold=1.6f,story=.7f;
        public float Total { get { return Blackout+Crest+Phrase+Hold+Story; } }
        public float Blackout { get { return Math.Max(.1f,blackout); } }
        public float Crest { get { return Math.Max(.1f,crest); } }
        public float Phrase { get { return Math.Max(.1f,phrase); } }
        public float Hold { get { return Math.Max(.1f,hold); } }
        public float Story { get { return Math.Max(.1f,story); } }
    }
    public enum EntranceStage { None,Blackout,Crest,Proclamation,Story }
    public static class EntranceSequence
    {
        public static int CrestIndex(string crest){return crest=="olympus"?0:crest=="cosmos"?1:crest=="avalon"?2:-1;}
        public static float PhraseStart(EntranceConfig timing,bool hasCrest){return timing.Blackout+(hasCrest?timing.Crest:0);}
        public static EntranceStage Stage(EntranceConfig timing,bool hasCrest,float elapsed)
        {
            if(elapsed<timing.Blackout)return EntranceStage.Blackout;
            if(hasCrest&&elapsed<PhraseStart(timing,true))return EntranceStage.Crest;
            return elapsed<timing.Total-timing.Story?EntranceStage.Proclamation:EntranceStage.Story;
        }
    }
}
