import pandas as pd
import joblib
import json
from pathlib import Path
from sklearn.ensemble import RandomForestClassifier
from sklearn.model_selection import train_test_split
from sklearn.metrics import accuracy_score, classification_report, roc_auc_score

# Create models folder
Path("models").mkdir(exist_ok=True)

# Load historical sensor dataset
data = pd.read_csv("data/sensor_data.csv")

# Select sensor features and target
features = [
    "temperature",
    "vibration",
    "pressure",
    "rpm",
    "humidity"
]

X = data[features]
y = data["failure_within_24h"]

# Split dataset
X_train, X_test, y_train, y_test = train_test_split(
    X,
    y,
    test_size=0.2,
    random_state=42,
    stratify=y
)

# Train Random Forest model
model = RandomForestClassifier(
    n_estimators=150,
    max_depth=10,
    random_state=42,
    class_weight="balanced"
)

model.fit(X_train, y_train)

# Evaluate model
predictions = model.predict(X_test)
probabilities = model.predict_proba(X_test)[:, 1]

accuracy = accuracy_score(y_test, predictions)
auc = roc_auc_score(y_test, probabilities)

print("Model training completed!")
print("Accuracy:", round(accuracy, 4))
print("ROC AUC:", round(auc, 4))
print(classification_report(y_test, predictions))

# Save trained model
joblib.dump(model, "models/failure_model.joblib")

# Save evaluation metrics
metrics = {
    "accuracy": float(accuracy),
    "roc_auc": float(auc)
}

with open("models/metrics.json", "w") as file:
    json.dump(metrics, file, indent=4)

print("Model saved in models/failure_model.joblib")
print("Metrics saved in models/metrics.json")
