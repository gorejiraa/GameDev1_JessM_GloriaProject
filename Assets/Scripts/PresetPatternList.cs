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
    M_DirectionalSweeps,
    N_ReverseWaltz,
    O_VerticalWaltz,
    P_FinalStraw,
    Q_BrokenWaltz,
    R_HatTrick,
    S_CurtainCallShimmy,
    RandomEasy = 101,
    RandomHalfbeat = 102
 
}

[CreateAssetMenu(fileName = "PresetPatternList", menuName = "Scriptable Objects/PresetPatternList")]
public class PresetPatternList : ScriptableObject
{
    public List<Pattern> Patterns;
}
