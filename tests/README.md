# Focused clean-distribution regressions

From the repository root in PowerShell:

```powershell
$env:PYTHONPATH = (Resolve-Path resources/relate-preview/bridge).Path + ';' + (Resolve-Path tests).Path
py -3 -B -m unittest test_operational_reference test_clean_resource_closure test_product_runtime test_product_sprint -v
py -3 -B tests/test_schema_semantics.py --output-dir <external-results-folder> --validate-json-contracts
```

Use the approved Python interpreter and existing `jsonschema` dependency. These
tests perform no model inference or live database query. They cover canonical
reference binding and tamper rejection, both dataset resource closures, model
transport budgets, consent/token/snapshot isolation and deterministic Guided
control. The schema suite validates the retained semantic definitions and JSON
contracts. Other retained tests are reproducibility resources for their named
components; standalone script tests may require explicit output arguments.

The WPF conversation input regression runs on Windows:

```powershell
dotnet run --project tests/ConversationInput/ConversationInput.csproj -c Release
```

It reproduces the original `VisualTreeHelper.GetParent(Run)` exception, then
raises the actual conversation event with verified `OriginalSource=Run` and
checks plain text, selectable RichTextBox content and button text. A temporary
off-screen WPF window supplies the real loaded logical/visual tree. No model or
investigation is started.

To test an extracted portable payload rather than source resources, set
`WPS_TEST_RESOURCES` to its `candidate/resources` directory for
`test_clean_resource_closure`. Operational qualification remains a separate
bounded Windows campaign; passing offline tests does not establish readiness,
investigation authorization or production suitability.
