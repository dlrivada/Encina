```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.40GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     | 2.442 μs | 0.0188 μs | 0.0124 μs |  1.00 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 5.816 μs | 0.0579 μs | 0.0383 μs |  2.38 |    0.02 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     | 1.422 μs | 0.0234 μs | 0.0155 μs |  0.58 |    0.01 | 0.0591 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     | 3.656 μs | 0.0238 μs | 0.0124 μs |  1.50 |    0.01 | 0.2251 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     | 2.473 μs | 0.0242 μs | 0.0144 μs |  1.01 |    0.01 | 0.1411 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 5.672 μs | 0.0402 μs | 0.0266 μs |  2.32 |    0.02 | 0.3510 |    5944 B |        2.48 |
|                                      |            |                |             |          |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           | 2.457 μs | 0.2649 μs | 0.0145 μs |  1.00 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 5.785 μs | 1.2942 μs | 0.0709 μs |  2.36 |    0.03 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           | 1.366 μs | 0.0461 μs | 0.0025 μs |  0.56 |    0.00 | 0.0591 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           | 3.749 μs | 0.9007 μs | 0.0494 μs |  1.53 |    0.02 | 0.2251 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           | 2.417 μs | 0.3434 μs | 0.0188 μs |  0.98 |    0.01 | 0.1411 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 5.683 μs | 0.3065 μs | 0.0168 μs |  2.31 |    0.01 | 0.3510 |    5944 B |        2.48 |
