using System;

public interface IPreparationProgress
{
    float Progress { get; }
    float ReadyStart { get; }
    bool IsPreparing { get; }
    bool IsReady { get; }
    bool IsOvercooked { get; }
    string ActivityLabel { get; }
    string ReadyLabel { get; }
    string OverdoneLabel { get; }
    event Action<float> ProgressChanged;
    event Action Ready;
}
