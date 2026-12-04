using System.Collections.Generic;
using UnityEngine;

public enum PatternName
{
    Blanks,
    A_RepeatedSlides,
    B_AlternatingSlides,
    C_VerticalCombination,
    D_MixedCombination,
    E_DoubleSwitch,
    F_CrossPattern,
    G_RapidAlternation,
    H_DoubleTrouble,
    I_VerticalChaos,
    J_Whiplash,
    K_Barrage,
    L_GrandFinale,
    RandomEasy = 101,
    RandomMedium = 102,
    RandomHalfbeat = 103
}

[CreateAssetMenu(fileName = "PresetPatternList", menuName = "Scriptable Objects/PresetPatternList")]
public class PresetPatternList : ScriptableObject
{
    public List<Pattern> Patterns;
}
