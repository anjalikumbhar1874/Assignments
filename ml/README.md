ML folder
=======

This folder contains simple utilities for preparing ML datasets from the SmartTask application data and running inference from the Web API.

Files
- `json_to_csv.py` - Convert `tasks.json` into a CSV dataset suitable for training.
- `train_models.py` - Train regression and classification models and save them to `ml/models/`.
- `infer.py` - Lightweight inference wrapper that loads trained models and performs predictions (used by the Web API).
- `requirements.txt` - Python dependencies for ML scripts.

Quick start
-----------
1. Create a Python virtual environment and install dependencies:

   ```bash
   python -m venv .venv
   .venv\Scripts\activate    # Windows
   # or
   source .venv/bin/activate # macOS/Linux
   pip install -r ml/requirements.txt
   ```

2. Generate CSV dataset from app JSON (if needed):

   ```bash
   python ml/json_to_csv.py --input SmartTask.ConsoleApp/tasks.json --output ml/dataset.csv
   ```

3. Train models:

   ```bash
   python ml/train_models.py --input ml/dataset.csv --outdir ml/models
   ```

   This creates `ml/models/regression_pipeline.joblib` and `ml/models/classification_pipeline.joblib` and `ml/models/metrics.json`.

Inference from the Web API
--------------------------
The Web API includes endpoints that call `ml/infer.py` to run model inference. Make sure the models have been trained and saved in `ml/models/`.

Start the Web API (from the `SmartTask.WebApi` project) using `dotnet run` or from Visual Studio. Note the base URL in the console output (e.g., `https://localhost:5001`).

Example curl calls (replace base URL with your running API URL):

Predict duration (POST JSON):

```bash
curl -X POST "https://localhost:5001/api/ml/predict-duration" \
  -H "Content-Type: application/json" \
  -d "{\"TaskCategory\":\"work\", \"EstimatedDuration\": 120, \"Priority\": 1}"
```

Risk score (POST JSON):

```bash
curl -X POST "https://localhost:5001/api/ml/risk-score" \
  -H "Content-Type: application/json" \
  -d "{\"TaskCategory\":\"personal\", \"EstimatedDuration\": 60, \"Priority\": 2}"
```

What to add to your environment
-------------------------------
- Python 3.8+ and the packages listed in `ml/requirements.txt`.
- `joblib` and `scikit-learn` are used for model serialization and inference in `infer.py`.

Notes and limitations
---------------------
- The Web API invokes the local Python interpreter using `python`. Ensure `python` is on the PATH for the process that runs the Web API.
- The inference wrapper is a simple bridge suitable for development. For production, consider a dedicated model microservice (FastAPI/Flask) or ML model deployment (Azure ML, Docker container) instead of spawning Python from ASP.NET.
- The `ml/infer.py` script expects the models to be in `ml/models/` relative to the repository root. If your deployment layout differs, update the path in `infer.py` or ensure the models are copied.

If you want, I can:
- Add a dedicated FastAPI microservice instead of spawning Python from the Web API,
- Add a .NET-native ML.NET model implementation, or
- Add unit tests and example requests for the new endpoints.
