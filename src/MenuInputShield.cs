using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Give the editor its own UI event routing without pausing simulation or leaving
// game action maps active while a numeric field has focus.
public sealed class MenuInputShield
{
    readonly List<EventSystem> systems=new List<EventSystem>();
    readonly List<PlayerInput> inputs=new List<PlayerInput>();
    GameObject editorSystem;
    bool acquired;
    public void Acquire()
    {
        if(acquired)return;acquired=true;
        try
        {
            foreach(EventSystem system in UnityEngine.Object.FindObjectsOfType<EventSystem>())if(system.enabled){systems.Add(system);system.enabled=false;}
            foreach(PlayerInput input in UnityEngine.Object.FindObjectsOfType<PlayerInput>())if(input.inputIsActive){inputs.Add(input);input.DeactivateInput();}
            editorSystem=new GameObject("Ultimate Changes input",typeof(EventSystem),typeof(StandaloneInputModule));
            UnityEngine.Object.DontDestroyOnLoad(editorSystem);
            Maintain();
        }
        catch{Release();throw;}
    }
    public void Maintain()
    {
        if(!acquired||editorSystem==null)return;
        foreach(EventSystem system in UnityEngine.Object.FindObjectsOfType<EventSystem>())
            if(system.gameObject!=editorSystem&&system.enabled){if(!systems.Contains(system))systems.Add(system);system.enabled=false;}
        foreach(PlayerInput input in UnityEngine.Object.FindObjectsOfType<PlayerInput>())
            if(input.inputIsActive){if(!inputs.Contains(input))inputs.Add(input);input.DeactivateInput();}
        EventSystem own=editorSystem.GetComponent<EventSystem>();own.enabled=true;EventSystem.current=own;
    }
    public void Release()
    {
        if(!acquired)return;acquired=false;
        if(editorSystem!=null){editorSystem.SetActive(false);UnityEngine.Object.Destroy(editorSystem);editorSystem=null;}
        foreach(EventSystem system in systems)if(system!=null)system.enabled=true;
        foreach(PlayerInput input in inputs)if(input!=null&&input.isActiveAndEnabled)input.ActivateInput();
        systems.Clear();inputs.Clear();
    }
}
