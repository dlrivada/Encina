```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  4.631 μs |  0.2394 μs | 0.1252 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 11.587 μs |  0.4709 μs | 0.3115 μs |  2.50 |    0.09 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.460 μs |  0.0412 μs | 0.0245 μs |  0.53 |    0.02 | 0.0763 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  7.598 μs |  0.4561 μs | 0.3017 μs |  1.64 |    0.08 | 0.2365 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  4.915 μs |  0.0926 μs | 0.0612 μs |  1.06 |    0.03 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 12.075 μs |  0.3408 μs | 0.2254 μs |  2.61 |    0.08 | 0.3510 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |            |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  5.161 μs |  0.1697 μs | 0.0093 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 12.089 μs |  8.5375 μs | 0.4680 μs |  2.34 |    0.08 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.862 μs |  0.2269 μs | 0.0124 μs |  0.55 |    0.00 | 0.0763 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  7.593 μs |  3.1689 μs | 0.1737 μs |  1.47 |    0.03 | 0.2289 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  4.919 μs |  1.2139 μs | 0.0665 μs |  0.95 |    0.01 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 12.036 μs | 14.9414 μs | 0.8190 μs |  2.33 |    0.14 | 0.3510 |   5.95 KB |        2.34 |
