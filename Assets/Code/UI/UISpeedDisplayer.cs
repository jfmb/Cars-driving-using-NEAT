using NeatSimulation.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;

[RequireComponent(typeof(VehicleControllerBase))]
public class UISpeedDisplayer : MonoBehaviour
{
    [SerializeField] private VehicleControllerBase vehicleController;
    [SerializeField]private TMP_Text label;
    
    private void Start()
    {
        vehicleController = GetComponent<VehicleControllerBase>();
        Assert.IsNotNull(vehicleController,"vehicleController != null");
    }

    private void FixedUpdate()
    {
        label.text = vehicleController.GetCurrentSpeed().ToString("F2");
    }
}
