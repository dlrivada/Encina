```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     | 3.668 μs | 0.0358 μs | 0.0237 μs |  1.00 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 8.297 μs | 0.0661 μs | 0.0394 μs |  2.26 |    0.02 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     | 1.921 μs | 0.0174 μs | 0.0104 μs |  0.52 |    0.00 | 0.0572 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     | 5.409 μs | 0.0540 μs | 0.0321 μs |  1.47 |    0.01 | 0.2213 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     | 3.483 μs | 0.0181 μs | 0.0108 μs |  0.95 |    0.01 | 0.1411 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 8.106 μs | 0.1189 μs | 0.0786 μs |  2.21 |    0.02 | 0.3510 |    5944 B |        2.48 |
|                                      |            |                |             |          |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           | 3.589 μs | 0.8876 μs | 0.0487 μs |  1.00 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 8.583 μs | 3.5256 μs | 0.1932 μs |  2.39 |    0.05 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           | 1.995 μs | 1.1966 μs | 0.0656 μs |  0.56 |    0.02 | 0.0572 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           | 5.274 μs | 0.4193 μs | 0.0230 μs |  1.47 |    0.02 | 0.2213 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           | 3.495 μs | 0.3629 μs | 0.0199 μs |  0.97 |    0.01 | 0.1411 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 8.294 μs | 0.3284 μs | 0.0180 μs |  2.31 |    0.03 | 0.3510 |    5944 B |        2.48 |
