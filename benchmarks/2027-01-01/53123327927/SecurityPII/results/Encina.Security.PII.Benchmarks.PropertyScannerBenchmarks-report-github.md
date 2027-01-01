```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  4.312 μs | 0.0469 μs | 0.0310 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 10.451 μs | 0.0495 μs | 0.0259 μs |  2.42 |    0.02 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.433 μs | 0.0160 μs | 0.0095 μs |  0.56 |    0.00 | 0.0763 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  6.650 μs | 0.0414 μs | 0.0274 μs |  1.54 |    0.01 | 0.2365 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  4.233 μs | 0.0253 μs | 0.0167 μs |  0.98 |    0.01 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 10.169 μs | 0.0973 μs | 0.0644 μs |  2.36 |    0.02 | 0.3510 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  4.225 μs | 0.5952 μs | 0.0326 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 10.503 μs | 1.9236 μs | 0.1054 μs |  2.49 |    0.03 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.421 μs | 0.3443 μs | 0.0189 μs |  0.57 |    0.01 | 0.0763 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  6.809 μs | 2.0686 μs | 0.1134 μs |  1.61 |    0.03 | 0.2365 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  4.202 μs | 0.8238 μs | 0.0452 μs |  0.99 |    0.01 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 10.500 μs | 1.4111 μs | 0.0773 μs |  2.49 |    0.02 | 0.3510 |   5.95 KB |        2.34 |
