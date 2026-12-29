```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.75 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  4.308 μs | 0.0385 μs | 0.0229 μs |  1.00 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 11.380 μs | 0.0198 μs | 0.0118 μs |  2.64 |    0.01 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.442 μs | 0.0124 μs | 0.0082 μs |  0.57 |    0.00 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  7.192 μs | 0.0427 μs | 0.0282 μs |  1.67 |    0.01 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  4.190 μs | 0.0220 μs | 0.0146 μs |  0.97 |    0.01 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 11.272 μs | 0.1718 μs | 0.1022 μs |  2.62 |    0.03 | 0.0610 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  4.253 μs | 0.3149 μs | 0.0173 μs |  1.00 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 11.371 μs | 0.4882 μs | 0.0268 μs |  2.67 |    0.01 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.467 μs | 0.4884 μs | 0.0268 μs |  0.58 |    0.01 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  7.117 μs | 0.5853 μs | 0.0321 μs |  1.67 |    0.01 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  4.228 μs | 0.2664 μs | 0.0146 μs |  0.99 |    0.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 11.093 μs | 0.4449 μs | 0.0244 μs |  2.61 |    0.01 | 0.0610 |   5.95 KB |        2.34 |
