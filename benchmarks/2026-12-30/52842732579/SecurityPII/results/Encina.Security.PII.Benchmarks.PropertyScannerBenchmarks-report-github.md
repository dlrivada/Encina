```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| MaskObject_SingleField_WarmCache     | Job-YFEFPZ | 10             | Default     |  3.808 μs | 0.0144 μs | 0.0095 μs |  1.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | Job-YFEFPZ | 10             | Default     | 10.219 μs | 0.0475 μs | 0.0314 μs |  2.68 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | Job-YFEFPZ | 10             | Default     |  2.187 μs | 0.0130 μs | 0.0086 μs |  0.57 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | Job-YFEFPZ | 10             | Default     |  6.301 μs | 0.0118 μs | 0.0070 μs |  1.65 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | Job-YFEFPZ | 10             | Default     |  3.736 μs | 0.0074 μs | 0.0049 μs |  0.98 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | Job-YFEFPZ | 10             | Default     |  9.933 μs | 0.0204 μs | 0.0122 μs |  2.61 | 0.0610 |   5.95 KB |        2.34 |
|                                      |            |                |             |           |           |           |       |        |           |             |
| MaskObject_SingleField_WarmCache     | ShortRun   | 3              | 1           |  3.769 μs | 0.0625 μs | 0.0034 μs |  1.00 | 0.0305 |   2.54 KB |        1.00 |
| MaskObject_MultiField_WarmCache      | ShortRun   | 3              | 1           | 10.183 μs | 0.2128 μs | 0.0117 μs |  2.70 | 0.0763 |   6.25 KB |        2.46 |
| MaskObject_NoAttributes_WarmCache    | ShortRun   | 3              | 1           |  2.245 μs | 0.0847 μs | 0.0046 μs |  0.60 | 0.0153 |    1.3 KB |        0.51 |
| MaskObject_MixedAttributes_WarmCache | ShortRun   | 3              | 1           |  6.333 μs | 0.1791 μs | 0.0098 μs |  1.68 | 0.0458 |   3.95 KB |        1.55 |
| MaskForAudit_SingleField             | ShortRun   | 3              | 1           |  3.713 μs | 0.1263 μs | 0.0069 μs |  0.99 | 0.0305 |   2.54 KB |        1.00 |
| MaskForAudit_NonGeneric              | ShortRun   | 3              | 1           |  9.986 μs | 0.6619 μs | 0.0363 μs |  2.65 | 0.0610 |   5.95 KB |        2.34 |
