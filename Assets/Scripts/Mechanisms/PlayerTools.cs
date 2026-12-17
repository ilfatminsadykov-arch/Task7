using UnityEngine;

// Действия игрока в режиме подготовки: выбор и поворот балок, перенос груза.
public class PlayerTools : MonoBehaviour
{
    public float keyRotateSpeed = 60f;  // градусов в секунду при удержании Q/E
    public float scrollStep = 5f;       // градусов за один щелчок колеса

    public RotatablePlatform Selected { get; private set; }
    DraggableWeight dragged;

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Paused) return;
        if (gm.State != GameState.Setup) { Deselect(); StopDrag(); return; }

        var cam = Camera.main;
        if (cam == null) return;
        Vector2 mouse = cam.ScreenToWorldPoint(GameInput.MouseScreen);

        if (GameInput.MouseDown && !gm.IsPointerOverHud(GameInput.MouseScreen))
        {
            DraggableWeight weight = null;
            RotatablePlatform platform = null;
            IClickable clickable = null;
            foreach (var col in Physics2D.OverlapPointAll(mouse))
            {
                if (weight == null) weight = col.GetComponent<DraggableWeight>();
                if (platform == null) platform = col.GetComponent<RotatablePlatform>();
                if (clickable == null) clickable = col.GetComponent<IClickable>();
            }

            if (weight != null) { Deselect(); dragged = weight; dragged.BeginDrag(mouse); Sfx.Play("click", 0.5f); }
            else if (platform != null) { Select(platform); Sfx.Play("click", 0.5f); }
            else if (clickable != null) { Deselect(); clickable.Click(); Sfx.Play("click", 0.7f); }
            else Deselect();
        }

        if (dragged != null)
        {
            if (GameInput.MouseHeld) dragged.DragTo(mouse);
            else StopDrag();
        }

        if (Selected != null)
        {
            float d = 0;
            if (GameInput.RotateLeftHeld) d += keyRotateSpeed * Time.deltaTime;
            if (GameInput.RotateRightHeld) d -= keyRotateSpeed * Time.deltaTime;
            d += GameInput.ScrollSign * scrollStep;
            if (d != 0) Selected.RotateBy(d);
        }
    }

    void Select(RotatablePlatform p)
    {
        Deselect();
        Selected = p;
        p.SetSelected(true);
    }

    public void Deselect()
    {
        if (Selected != null) Selected.SetSelected(false);
        Selected = null;
    }

    void StopDrag()
    {
        if (dragged != null) dragged.EndDrag();
        dragged = null;
    }
}
