using System;
using UnityEngine;

/// <summary>Hack bulmaca türleri. Her bölümün kendi türü olacak.</summary>
public enum PuzzleType
{
    NodeLink,
    Password
}

/// <summary>
/// Bütün hack bulmacalarının ortak temeli. Terminal bulmacayı bir metin ayarıyla başlatır,
/// bulmaca çözülünce Solved olayını gönderir.
/// </summary>
public abstract class HackingPuzzle : MonoBehaviour
{
    public event Action Solved;

    public bool IsSolved { get; private set; }

    /// <summary>Bulmacayı verilen ayarla sıfırdan kurar.</summary>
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
