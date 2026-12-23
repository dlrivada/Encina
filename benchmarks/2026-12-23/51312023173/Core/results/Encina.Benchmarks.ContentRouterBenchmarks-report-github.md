```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 743.9 ns |   4.15 ns | 2.47 ns |  1.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 516.4 ns |   0.94 ns | 0.62 ns |  0.69 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 501.5 ns |   2.04 ns | 1.35 ns |  0.67 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 780.0 ns |   3.22 ns | 2.13 ns |  1.05 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 776.6 ns |   1.10 ns | 0.58 ns |  1.04 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 267.0 ns |   1.08 ns | 0.71 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 487.6 ns |   3.22 ns | 2.13 ns |  0.66 | 0.0153 |    1280 B |        1.42 |
|                              |            |                |             |          |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 763.5 ns | 107.13 ns | 5.87 ns |  1.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 506.7 ns |   5.44 ns | 0.30 ns |  0.66 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 496.4 ns |  17.73 ns | 0.97 ns |  0.65 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 790.3 ns |  16.94 ns | 0.93 ns |  1.04 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 786.0 ns |  23.38 ns | 1.28 ns |  1.03 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 273.6 ns |  13.19 ns | 0.72 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 529.7 ns |  27.14 ns | 1.49 ns |  0.69 | 0.0153 |    1280 B |        1.42 |
