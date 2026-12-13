using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// One reusable panel supports both ordered switches and symbol locks.
public class PatternPuzzle : MonoBehaviour, IInteractable
{
    public string puzzleTitle = "Панель переключателей";
    public string[] choices = {"I","II","III","IV"};
    public int[] solution = {2,0,3,1};
    public DoorController targetDoor;
    public string nextObjective;
    public UnityEvent onSolved = new UnityEvent();
    [SerializeField] bool solved;
    readonly List<int> attempt = new List<int>();
    public bool IsSolved => solved;
    public bool IsConfigured
    {
        get
        {
            if (choices == null || choices.Length < 2 || choices.Length > 8 ||
                solution == null || solution.Length < 1 || solution.Length > 8) return false;
            var labels = new HashSet<string>();
            foreach (var choice in choices)
                if (string.IsNullOrWhiteSpace(choice) || !labels.Add(choice)) return false;
            foreach (var index in solution)
                if (index < 0 || index >= choices.Length) return false;
            return true;
        }
    }
    public string CurrentAttempt
    {
        get
        {
            if (!IsConfigured) return "";
            var labels = new List<string>();
            foreach (var index in attempt)
                if (index >= 0 && index < choices.Length) labels.Add(choices[index]);
            return string.Join("  /  ", labels);
        }
    }
    public int Count => attempt.Count;
    public int RequiredCount => IsConfigured ? solution.Length : 0;
    public string GetInteractionPrompt() => solved ? "Панель разблокирована" : "Осмотреть: " + puzzleTitle;
    public void Interact()
    {
        if (solved || GameplayUI.Instance == null) return;
        if (!IsConfigured) { Debug.LogWarning("Invalid pattern puzzle configuration", this); return; }
        ResetAttempt();
        GameplayUI.Instance.OpenPattern(this);
    }
    public void ResetAttempt() { attempt.Clear(); }
    public void Select(int index)
    {
        if (!solved && IsConfigured && index >= 0 && index < choices.Length && attempt.Count < solution.Length)
            attempt.Add(index);
    }
    public bool Submit()
    {
        if (solved || !IsConfigured || attempt.Count != solution.Length) return false;
        for (int i=0;i<solution.Length;i++)
            if (attempt[i]!=solution[i]) { ResetAttempt(); return false; }
        solved=true;
        if(targetDoor!=null) targetDoor.Unlock();
        if(!string.IsNullOrWhiteSpace(nextObjective)) ObjectiveManager.Set(nextObjective);
        onSolved.Invoke();
        return true;
    }
}