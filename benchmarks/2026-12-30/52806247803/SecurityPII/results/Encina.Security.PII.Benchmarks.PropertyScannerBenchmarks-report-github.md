```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  5.014 μs | 0.0318 μs | 0.0210 μs |  1.00 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 13.147 μs | 0.0416 μs | 0.0218 μs |  2.62 |    0.01 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.850 μs | 0.0141 μs | 0.0084 μs |  0.57 |    0.00 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  8.216 μs | 0.0374 μs | 0.0247 μs |  1.64 |    0.01 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  4.885 μs | 0.0297 μs | 0.0196 μs |  0.97 |    0.01 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 12.925 μs | 0.1199 μs | 0.0793 μs |  2.58 |    0.02 | 0.0610 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  4.914 μs | 0.1066 μs | 0.0058 μs |  1.00 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 13.242 μs | 2.4428 μs | 0.1339 μs |  2.69 |    0.02 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.877 μs | 0.1299 μs | 0.0071 μs |  0.59 |    0.00 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  8.215 μs | 0.5206 μs | 0.0285 μs |  1.67 |    0.01 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  4.823 μs | 0.3867 μs | 0.0212 μs |  0.98 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 13.332 μs | 7.9338 μs | 0.4349 μs |  2.71 |    0.08 | 0.0610 |   5.95 KB |        2.34 |
