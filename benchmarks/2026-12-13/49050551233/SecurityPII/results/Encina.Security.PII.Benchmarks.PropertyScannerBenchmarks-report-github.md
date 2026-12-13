```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.55 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                               | Job        | IterationCount | LaunchCount | WarmupCount | Mean | Error | Ratio | RatioSD | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------ |-----:|------:|------:|--------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     | 3           |   NA |    NA |     ? |       ? |           ? |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 3           |   NA |    NA |     ? |       ? |           ? |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     | 3           |   NA |    NA |     ? |       ? |           ? |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     | 3           |   NA |    NA |     ? |       ? |           ? |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     | 3           |   NA |    NA |     ? |       ? |           ? |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 3           |   NA |    NA |     ? |       ? |           ? |
|                                      |            |                |             |             |      |       |       |         |             |
| MaskObject_SingleField_WarmCache     | MediumRun  | 15             | 2           | 10          |   NA |    NA |     ? |       ? |           ? |
| MaskObject_MultiField_WarmCache      | MediumRun  | 15             | 2           | 10          |   NA |    NA |     ? |       ? |           ? |
| MaskObject_NoAttributes_WarmCache    | MediumRun  | 15             | 2           | 10          |   NA |    NA |     ? |       ? |           ? |
| MaskObject_MixedAttributes_WarmCache | MediumRun  | 15             | 2           | 10          |   NA |    NA |     ? |       ? |           ? |
| MaskForAudit_SingleField             | MediumRun  | 15             | 2           | 10          |   NA |    NA |     ? |       ? |           ? |
| MaskForAudit_NonGeneric              | MediumRun  | 15             | 2           | 10          |   NA |    NA |     ? |       ? |           ? |

Benchmarks with issues:
  PropertyScannerBenchmarks.MaskObject_SingleField_WarmCache: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  PropertyScannerBenchmarks.MaskObject_MultiField_WarmCache: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  PropertyScannerBenchmarks.MaskObject_NoAttributes_WarmCache: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  PropertyScannerBenchmarks.MaskObject_MixedAttributes_WarmCache: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  PropertyScannerBenchmarks.MaskForAudit_SingleField: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  PropertyScannerBenchmarks.MaskForAudit_NonGeneric: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  PropertyScannerBenchmarks.MaskObject_SingleField_WarmCache: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PropertyScannerBenchmarks.MaskObject_MultiField_WarmCache: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PropertyScannerBenchmarks.MaskObject_NoAttributes_WarmCache: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PropertyScannerBenchmarks.MaskObject_MixedAttributes_WarmCache: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PropertyScannerBenchmarks.MaskForAudit_SingleField: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  PropertyScannerBenchmarks.MaskForAudit_NonGeneric: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
