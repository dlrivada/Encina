```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                               | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     | 3           | 3.096 μs | 0.0090 μs | 0.0059 μs |  1.00 |    0.00 | 0.0267 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 3           | 7.914 μs | 0.0163 μs | 0.0097 μs |  2.56 |    0.01 | 0.0610 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     | 3           | 1.694 μs | 0.0063 μs | 0.0042 μs |  0.55 |    0.00 | 0.0114 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     | 3           | 4.882 μs | 0.0113 μs | 0.0067 μs |  1.58 |    0.00 | 0.0381 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     | 3           | 3.016 μs | 0.0113 μs | 0.0067 μs |  0.97 |    0.00 | 0.0267 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 3           | 7.718 μs | 0.0268 μs | 0.0177 μs |  2.49 |    0.01 | 0.0610 |    5944 B |        2.48 |
|                                      |            |                |             |             |          |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | MediumRun  | 15             | 2           | 10          | 3.074 μs | 0.0154 μs | 0.0230 μs |  1.00 |    0.00 | 0.0267 |    2400 B |        1.00 |
| MaskObject_MultiField_WarmCache      | MediumRun  | 15             | 2           | 10          | 7.944 μs | 0.0082 μs | 0.0112 μs |  2.58 |    0.02 | 0.0610 |    6248 B |        2.60 |
| MaskObject_NoAttributes_WarmCache    | MediumRun  | 15             | 2           | 10          | 1.686 μs | 0.0138 μs | 0.0203 μs |  0.55 |    0.01 | 0.0114 |    1008 B |        0.42 |
| MaskObject_MixedAttributes_WarmCache | MediumRun  | 15             | 2           | 10          | 4.889 μs | 0.0063 μs | 0.0092 μs |  1.59 |    0.01 | 0.0381 |    3784 B |        1.58 |
| MaskForAudit_SingleField             | MediumRun  | 15             | 2           | 10          | 3.043 μs | 0.0132 μs | 0.0194 μs |  0.99 |    0.01 | 0.0267 |    2400 B |        1.00 |
| MaskForAudit_NonGeneric              | MediumRun  | 15             | 2           | 10          | 7.751 μs | 0.0127 μs | 0.0187 μs |  2.52 |    0.02 | 0.0610 |    5944 B |        2.48 |
