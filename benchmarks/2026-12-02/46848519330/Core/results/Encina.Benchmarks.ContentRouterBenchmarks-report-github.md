```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.08 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 827.3 ns |   2.49 ns | 1.48 ns |  1.00 | 0.0114 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 615.7 ns |   1.82 ns | 1.21 ns |  0.74 | 0.0067 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 613.3 ns |   4.08 ns | 2.70 ns |  0.74 | 0.0067 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 867.1 ns |   4.47 ns | 2.34 ns |  1.05 | 0.0114 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 868.7 ns |   3.73 ns | 2.47 ns |  1.05 | 0.0114 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 279.5 ns |   1.39 ns | 0.92 ns |  0.34 | 0.0067 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 552.4 ns |   2.43 ns | 1.60 ns |  0.67 | 0.0153 |    1280 B |        1.31 |
|                              |            |                |             |          |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 837.2 ns |  51.85 ns | 2.84 ns |  1.00 | 0.0114 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 622.3 ns |  43.33 ns | 2.38 ns |  0.74 | 0.0067 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 621.4 ns |  77.79 ns | 4.26 ns |  0.74 | 0.0067 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 859.5 ns |  16.17 ns | 0.89 ns |  1.03 | 0.0114 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 865.3 ns |  99.01 ns | 5.43 ns |  1.03 | 0.0114 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 276.1 ns | 101.47 ns | 5.56 ns |  0.33 | 0.0067 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 490.3 ns |  59.21 ns | 3.25 ns |  0.59 | 0.0153 |    1280 B |        1.31 |
