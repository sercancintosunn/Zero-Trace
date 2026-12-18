using System;
using UnityEngine;

public enum PuzzleType
{
    NodeLink,   
    Password,   
    Binary,     
    CodeOrder,  
    LogicCircuit, 
    SignalRoute,  
    GeminiNodeLink, 
    Tangram,      
}


public abstract class HackingPuzzle : MonoBehaviour
{
    public event Action Solved;

    public bool IsSolved { get; private set; }

  
    public abstract PuzzleType Kind { get; }


    public abstract string Title { get; }


    public abstract string Instructions { get; }

   
    public virtual bool UsesCustomLayout => false;

    public void Begin(string config)
    {
        IsSolved = false;
        Build(config);
    }

    protected abstract void Build(string config);

    protected void MarkSolved()
    {
        if (IsSolved) return;
        IsSolved = true;
        Solved?.Invoke();
    }
}
