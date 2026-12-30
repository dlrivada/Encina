```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  4.246 μs | 0.0323 μs | 0.0214 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 10.316 μs | 0.0274 μs | 0.0163 μs |  2.43 |    0.01 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.438 μs | 0.0314 μs | 0.0208 μs |  0.57 |    0.01 | 0.0763 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  6.717 μs | 0.0700 μs | 0.0463 μs |  1.58 |    0.01 | 0.2365 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  4.186 μs | 0.0343 μs | 0.0204 μs |  0.99 |    0.01 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     | 10.291 μs | 0.0644 μs | 0.0383 μs |  2.42 |    0.01 | 0.3510 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |           |           |       |         |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  4.284 μs | 0.3158 μs | 0.0173 μs |  1.00 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 10.617 μs | 0.5785 μs | 0.0317 μs |  2.48 |    0.01 | 0.3815 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.453 μs | 0.2723 μs | 0.0149 μs |  0.57 |    0.00 | 0.0763 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  6.680 μs | 1.1518 μs | 0.0631 μs |  1.56 |    0.01 | 0.2365 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  4.201 μs | 0.3176 μs | 0.0174 μs |  0.98 |    0.00 | 0.1526 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           | 10.059 μs | 1.6475 μs | 0.0903 μs |  2.35 |    0.02 | 0.3510 |   5.95 KB |        2.34 |
