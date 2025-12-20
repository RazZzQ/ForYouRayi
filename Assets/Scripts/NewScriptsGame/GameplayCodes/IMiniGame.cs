using UnityEngine;

public interface IMiniGame
{
    void Begin(PortalPiece piece, System.Action onCompleted);
    void Cancel();
}
