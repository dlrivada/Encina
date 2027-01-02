```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  5.424 μs | 0.0654 μs | 0.0389 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 13.361 μs | 0.1064 μs | 0.0704 μs |  2.46 |    0.02 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  3.112 μs | 0.0655 μs | 0.0433 μs |  0.57 |    0.01 | 0.0763 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  8.512 μs | 0.0228 μs | 0.0119 μs |  1.57 |    0.01 | 0.2289 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  5.412 μs | 0.0211 μs | 0.0126 μs |  1.00 |    0.01 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 12.928 μs | 0.1079 μs | 0.0642 μs |  2.38 |    0.02 | 0.3510 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  5.393 μs | 0.4338 μs | 0.0238 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 13.445 μs | 1.9937 μs | 0.1093 μs |  2.49 |    0.02 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  3.155 μs | 0.1434 μs | 0.0079 μs |  0.58 |    0.00 | 0.0763 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  8.583 μs | 0.4765 μs | 0.0261 μs |  1.59 |    0.01 | 0.2289 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  5.542 μs | 1.2857 μs | 0.0705 μs |  1.03 |    0.01 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 12.780 μs | 0.8458 μs | 0.0464 μs |  2.37 |    0.01 | 0.3510 |   5.95 KB |        2.34 |
