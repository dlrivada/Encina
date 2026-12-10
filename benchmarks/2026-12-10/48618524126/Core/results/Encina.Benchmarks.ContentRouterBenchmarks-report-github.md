```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|---------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 740.7 ns |  3.12 ns | 2.06 ns |  1.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 500.4 ns |  2.08 ns | 1.38 ns |  0.68 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 505.3 ns |  2.32 ns | 1.54 ns |  0.68 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 775.1 ns |  4.67 ns | 3.09 ns |  1.05 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 789.3 ns |  5.41 ns | 3.58 ns |  1.07 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 269.1 ns |  0.96 ns | 0.63 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 484.9 ns |  2.78 ns | 1.45 ns |  0.65 | 0.0153 |    1280 B |        1.42 |
|                              |            |                |             |          |          |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 754.5 ns | 19.71 ns | 1.08 ns |  1.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 499.7 ns | 45.51 ns | 2.49 ns |  0.66 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 498.0 ns | 13.58 ns | 0.74 ns |  0.66 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 788.3 ns | 21.50 ns | 1.18 ns |  1.04 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 783.9 ns | 22.46 ns | 1.23 ns |  1.04 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 274.1 ns | 38.52 ns | 2.11 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 478.8 ns | 34.17 ns | 1.87 ns |  0.63 | 0.0153 |    1280 B |        1.42 |
