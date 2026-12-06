using System;
using RadiationLab.Core;
using UnityEngine;

namespace RadiationLab.Runtime
{
    public sealed class MouseInteraction : MonoBehaviour
    {
        public ISimulationSession Session;
        public Camera ViewCamera;
        public Func<Vector2, bool> PointerOverUI;
        Plane dragPlane;
        Vector3 offset;
        bool dragging;

        void Update()
        {
            if (Session == null || ViewCamera == null) return;
            if (Input.GetKeyDown(KeyCode.Space)) Session.Paused = !Session.Paused;
            if (Input.GetKeyDown(KeyCode.Delete)) Session.DeleteSelected();
            if (Input.GetKeyDown(KeyCode.Escape)) Session.Select(-1);
            if (Input.GetMouseButtonUp(0)) dragging = false;
            if (Input.GetMouseButtonDown(0) && !(PointerOverUI?.Invoke(Input.mousePosition) ?? false))
            {
                if (Physics.Raycast(ViewCamera.ScreenPointToRay(Input.mousePosition), out var hit, 100))
                {
                    var view = hit.collider.GetComponent<BodyView>();
                    if (view == null) return;
                    Session.Select(view.Id);
                    Vector3 origin = view.transform.position;
                    bool vertical = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    dragPlane = new Plane(vertical ? ViewCamera.transform.forward : Vector3.up, origin);
                    var ray = ViewCamera.ScreenPointToRay(Input.mousePosition);
                    if (dragPlane.Raycast(ray, out float distance)) offset = origin - ray.GetPoint(distance);
                    dragging = true;
                }
                else Session.Select(-1);
            }
            if (dragging && Input.GetMouseButton(0))
            {
                var ray = ViewCamera.ScreenPointToRay(Input.mousePosition);
                if (!dragPlane.Raycast(ray, out float distance)) return;
                var p = ray.GetPoint(distance) + offset;
                Session.MoveSelected(new System.Numerics.Vector3(p.x,p.y,p.z));
            }
        }
    }
}
