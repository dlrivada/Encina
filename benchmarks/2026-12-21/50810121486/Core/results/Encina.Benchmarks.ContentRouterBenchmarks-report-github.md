```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 751.7 ns |   2.16 ns | 1.43 ns |  1.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 498.8 ns |   2.10 ns | 1.39 ns |  0.66 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 497.8 ns |   1.47 ns | 0.97 ns |  0.66 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 785.4 ns |   6.27 ns | 4.15 ns |  1.04 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 800.3 ns |   5.08 ns | 3.36 ns |  1.06 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 270.5 ns |   2.41 ns | 1.59 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 498.8 ns |   3.62 ns | 2.39 ns |  0.66 | 0.0153 |    1280 B |        1.42 |
|                              |            |                |             |          |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 755.2 ns |   7.03 ns | 0.39 ns |  1.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 500.0 ns |  13.39 ns | 0.73 ns |  0.66 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 501.5 ns |  17.52 ns | 0.96 ns |  0.66 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 790.5 ns | 115.41 ns | 6.33 ns |  1.05 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 789.2 ns |  85.69 ns | 4.70 ns |  1.04 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 273.6 ns |  58.30 ns | 3.20 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 500.8 ns |  39.69 ns | 2.18 ns |  0.66 | 0.0153 |    1280 B |        1.42 |
