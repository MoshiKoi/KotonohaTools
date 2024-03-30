namespace Kotonoha.Tools;

class UniDicFeatures(string[] parts)
{
    public string term { get => parts[0]; }
    public string pos1 { get => parts[4]; }
    public string pos2 { get => parts[5]; }
    public string pos3 { get => parts[6]; }
    public string pos4 { get => parts[7]; }
    public string cType { get => parts[8]; }
    public string cForm { get => parts[9]; }
    public string lForm { get => parts[10]; }
    public string lemma { get => parts[11]; }
    public string orth { get => parts[12]; }
    public string pron { get => parts[13]; }
    public string orthBase { get => parts[14]; }
    public string pronBase { get => parts[15]; }
    public string goshu { get => parts[16]; }
    public string iType { get => parts[17]; }
    public string iForm { get => parts[18]; }
    public string fType { get => parts[19]; }
    public string fForm { get => parts[20]; }
    public string iConType { get => parts[21]; }
    public string fConType { get => parts[22]; }
    public string type { get => parts[23]; }
    public string kana { get => parts[24]; }
    public string kanaBase { get => parts[25]; }
    public string form { get => parts[26]; }
    public string formBase { get => parts[27]; }
    public string aType { get => parts[28]; }
    public string aModType { get => parts[29]; }
    public string aConType { get => parts[30]; }
}