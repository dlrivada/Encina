```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                               | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     | 3           | 2.838 μs | 0.1627 μs | 0.1076 μs |  1.00 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 3           | 6.699 μs | 0.0616 μs | 0.0322 μs |  2.36 |    0.08 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     | 3           | 1.536 μs | 0.0087 μs | 0.0058 μs |  0.54 |    0.02 | 0.0591 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     | 3           | 4.142 μs | 0.0590 μs | 0.0351 μs |  1.46 |    0.05 | 0.2213 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     | 3           | 2.747 μs | 0.0631 μs | 0.0330 μs |  0.97 |    0.04 | 0.1411 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 3           | 6.339 μs | 0.1287 μs | 0.0766 μs |  2.24 |    0.08 | 0.3510 |    5944 B |        2.48 |
|                                      |            |                |             |             |          |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | MediumRun  | 15             | 2           | 10          | 2.775 μs | 0.0226 μs | 0.0325 μs |  1.00 |    0.00 | 0.1411 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | MediumRun  | 15             | 2           | 10          | 6.591 μs | 0.0575 μs | 0.0825 μs |  2.38 |    0.04 | 0.3662 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | MediumRun  | 15             | 2           | 10          | 1.517 μs | 0.0192 μs | 0.0269 μs |  0.55 |    0.01 | 0.0591 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | MediumRun  | 15             | 2           | 10          | 3.984 μs | 0.0574 μs | 0.0858 μs |  1.44 |    0.03 | 0.2213 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | MediumRun  | 15             | 2           | 10          | 2.721 μs | 0.0259 μs | 0.0372 μs |  0.98 |    0.02 | 0.1411 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | MediumRun  | 15             | 2           | 10          | 6.327 μs | 0.0641 μs | 0.0899 μs |  2.28 |    0.04 | 0.3510 |    5944 B |        2.48 |
