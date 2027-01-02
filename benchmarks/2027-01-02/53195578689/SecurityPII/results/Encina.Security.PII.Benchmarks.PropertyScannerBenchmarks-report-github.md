```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     | 3.117 μs | 0.0834 μs | 0.0551 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 7.338 μs | 0.1135 μs | 0.0751 μs |  2.35 |    0.05 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     | 1.789 μs | 0.0285 μs | 0.0188 μs |  0.57 |    0.01 | 0.0782 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     | 4.697 μs | 0.0903 μs | 0.0538 μs |  1.51 |    0.03 | 0.2365 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     | 2.974 μs | 0.0464 μs | 0.0276 μs |  0.95 |    0.02 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 7.400 μs | 0.2476 μs | 0.1473 μs |  2.37 |    0.06 | 0.3586 |   5.95 KB |        2.34 |
|                                      |            |                |             |          |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           | 3.105 μs | 0.9268 μs | 0.0508 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 7.589 μs | 2.6440 μs | 0.1449 μs |  2.44 |    0.05 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           | 1.809 μs | 0.3485 μs | 0.0191 μs |  0.58 |    0.01 | 0.0782 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           | 4.746 μs | 0.4928 μs | 0.0270 μs |  1.53 |    0.02 | 0.2365 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           | 3.025 μs | 0.1305 μs | 0.0072 μs |  0.97 |    0.01 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 7.646 μs | 3.6033 μs | 0.1975 μs |  2.46 |    0.07 | 0.3586 |   5.95 KB |        2.34 |
