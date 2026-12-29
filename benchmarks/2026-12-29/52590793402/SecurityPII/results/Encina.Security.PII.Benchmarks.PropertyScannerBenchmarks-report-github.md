```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  5.072 μs | 0.0238 μs | 0.0124 μs |  1.00 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 13.309 μs | 0.0710 μs | 0.0470 μs |  2.62 |    0.01 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.895 μs | 0.0084 μs | 0.0050 μs |  0.57 |    0.00 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  8.317 μs | 0.0671 μs | 0.0399 μs |  1.64 |    0.01 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  4.931 μs | 0.0493 μs | 0.0326 μs |  0.97 |    0.01 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 12.947 μs | 0.1086 μs | 0.0719 μs |  2.55 |    0.01 | 0.0610 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  4.994 μs | 0.0945 μs | 0.0052 μs |  1.00 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 13.126 μs | 0.2817 μs | 0.0154 μs |  2.63 |    0.00 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.921 μs | 1.7251 μs | 0.0946 μs |  0.58 |    0.02 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  8.250 μs | 0.2439 μs | 0.0134 μs |  1.65 |    0.00 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  4.881 μs | 0.1858 μs | 0.0102 μs |  0.98 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 12.974 μs | 0.7468 μs | 0.0409 μs |  2.60 |    0.01 | 0.0610 |   5.95 KB |        2.34 |
