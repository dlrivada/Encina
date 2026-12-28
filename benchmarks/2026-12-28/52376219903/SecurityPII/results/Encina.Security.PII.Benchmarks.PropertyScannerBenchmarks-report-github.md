```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  5.137 μs | 0.0143 μs | 0.0094 μs |  1.00 |    0.00 | 0.1373 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 11.913 μs | 0.0510 μs | 0.0337 μs |  2.32 |    0.01 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.703 μs | 0.0081 μs | 0.0048 μs |  0.53 |    0.00 | 0.0572 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  7.463 μs | 0.0271 μs | 0.0142 μs |  1.45 |    0.00 | 0.2213 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  4.970 μs | 0.0370 μs | 0.0245 μs |  0.97 |    0.00 | 0.1373 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 11.619 μs | 0.0323 μs | 0.0192 μs |  2.26 |    0.01 | 0.3510 |    5944 B |        2.48 |
|                                      |            |                |             |           |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  5.101 μs | 0.2873 μs | 0.0158 μs |  1.00 |    0.00 | 0.1373 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 12.218 μs | 0.6530 μs | 0.0358 μs |  2.40 |    0.01 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.742 μs | 0.2899 μs | 0.0159 μs |  0.54 |    0.00 | 0.0572 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  7.696 μs | 1.2180 μs | 0.0668 μs |  1.51 |    0.01 | 0.2136 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  5.085 μs | 0.5529 μs | 0.0303 μs |  1.00 |    0.01 | 0.1373 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 11.825 μs | 2.2352 μs | 0.1225 μs |  2.32 |    0.02 | 0.3510 |    5944 B |        2.48 |
