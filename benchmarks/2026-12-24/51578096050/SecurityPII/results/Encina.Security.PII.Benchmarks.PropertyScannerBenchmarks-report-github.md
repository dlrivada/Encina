```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  5.035 μs | 0.0218 μs | 0.0144 μs |  1.00 |    0.00 | 0.1373 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 12.134 μs | 0.1075 μs | 0.0711 μs |  2.41 |    0.01 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.693 μs | 0.0129 μs | 0.0077 μs |  0.53 |    0.00 | 0.0572 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  7.616 μs | 0.0356 μs | 0.0236 μs |  1.51 |    0.01 | 0.2213 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  5.003 μs | 0.0420 μs | 0.0278 μs |  0.99 |    0.01 | 0.1373 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 11.646 μs | 0.0742 μs | 0.0442 μs |  2.31 |    0.01 | 0.3510 |    5944 B |        2.48 |
|                                      |            |                |             |           |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  5.133 μs | 1.0144 μs | 0.0556 μs |  1.00 |    0.00 | 0.1373 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 12.592 μs | 0.9224 μs | 0.0506 μs |  2.45 |    0.02 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.647 μs | 0.1300 μs | 0.0071 μs |  0.52 |    0.00 | 0.0572 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  7.660 μs | 0.3715 μs | 0.0204 μs |  1.49 |    0.01 | 0.2136 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  4.982 μs | 0.1057 μs | 0.0058 μs |  0.97 |    0.01 | 0.1373 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 11.976 μs | 0.7404 μs | 0.0406 μs |  2.33 |    0.02 | 0.3510 |    5944 B |        2.48 |
