```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     | 3.104 μs | 0.0088 μs | 0.0058 μs |  1.00 | 0.0267 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 7.910 μs | 0.0343 μs | 0.0227 μs |  2.55 | 0.0610 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     | 1.666 μs | 0.0039 μs | 0.0026 μs |  0.54 | 0.0114 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     | 4.849 μs | 0.0185 μs | 0.0123 μs |  1.56 | 0.0381 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     | 2.984 μs | 0.0127 μs | 0.0084 μs |  0.96 | 0.0267 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 7.677 μs | 0.0132 μs | 0.0087 μs |  2.47 | 0.0610 |    5944 B |        2.48 |
|                                      |            |                |             |          |           |           |       |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           | 3.069 μs | 0.1591 μs | 0.0087 μs |  1.00 | 0.0267 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 7.897 μs | 0.1911 μs | 0.0105 μs |  2.57 | 0.0610 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           | 1.671 μs | 0.1610 μs | 0.0088 μs |  0.54 | 0.0114 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           | 4.852 μs | 0.1519 μs | 0.0083 μs |  1.58 | 0.0381 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           | 3.021 μs | 0.0750 μs | 0.0041 μs |  0.98 | 0.0267 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 7.708 μs | 0.2223 μs | 0.0122 μs |  2.51 | 0.0610 |    5944 B |        2.48 |
