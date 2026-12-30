```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  4.313 μs | 0.0208 μs | 0.0138 μs |  1.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 11.446 μs | 0.0470 μs | 0.0311 μs |  2.65 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.453 μs | 0.0098 μs | 0.0065 μs |  0.57 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  7.119 μs | 0.0503 μs | 0.0300 μs |  1.65 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  4.232 μs | 0.0788 μs | 0.0521 μs |  0.98 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 11.186 μs | 0.0791 μs | 0.0470 μs |  2.59 | 0.0610 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |           |           |       |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  4.242 μs | 0.2104 μs | 0.0115 μs |  1.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 11.413 μs | 0.8788 μs | 0.0482 μs |  2.69 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.447 μs | 0.0931 μs | 0.0051 μs |  0.58 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  7.133 μs | 0.8377 μs | 0.0459 μs |  1.68 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  4.265 μs | 0.2218 μs | 0.0122 μs |  1.01 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 11.137 μs | 0.2311 μs | 0.0127 μs |  2.63 | 0.0610 |   5.95 KB |        2.34 |
