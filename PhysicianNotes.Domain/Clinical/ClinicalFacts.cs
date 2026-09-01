namespace PhysicianNotes.Domain.Clinical;

public class ClinicalFacts
{
    public string? ChiefComplaint { get; set; }

    public List<string> Symptoms { get; set; } = [];
    public List<string> RelevantHistory { get; set; } = [];

    public List<string> Medications { get; set; } = [];
    public List<string> Allergies { get; set; } = [];

    public List<string> Findings { get; set; } = [];
    public List<string> Diagnoses { get; set; } = [];

    public List<string> Orders { get; set; } = [];
    public List<string> FollowUpInstructions { get; set; } = [];
    public List<string> PatientEducation { get; set; } = [];
}

//ChiefComplaint:
//Persistent cough

//Symptoms:
//- Cough
//- Fatigue

//Diagnoses:
//- Upper respiratory infection

//Orders:
//- Chest X-ray

//FollowUpInstructions:
//- Return if symptoms worsen

/*
 | Property               | Example                                                                                                                 |
| ---------------------- | ----------------------------------------------------------------------------------------------------------------------- |
| `ChiefComplaint`       | `"Persistent cough for three weeks"`                                                                                    |
| `Symptoms`             | `["Cough", "Fatigue", "Fever at night", "Shortness of breath"]`                                                         |
| `RelevantHistory`      | `["History of asthma", "Previous episodes of bronchitis"]`                                                              |
| `Medications`          | `["Albuterol inhaler", "Lisinopril 10 mg daily"]`                                                                       |
| `Allergies`            | `["Penicillin"]`                                                                                                        |
| `Findings`             | `["Temperature 100.2°F", "Wheezing noted on auscultation", "Oxygen saturation 96%"]`                                    |
| `Diagnoses`            | `["Acute bronchitis", "Asthma exacerbation"]`                                                                           |
| `Orders`               | `["Chest X-ray", "CBC", "COVID-19 test"]`                                                                               |
| `FollowUpInstructions` | `["Follow up in one week", "Return sooner if breathing worsens", "Seek emergency care for severe shortness of breath"]` |
| `PatientEducation`     | `["Increase fluid intake", "Use inhaler as prescribed", "Avoid cigarette smoke"]`                                       |

*/