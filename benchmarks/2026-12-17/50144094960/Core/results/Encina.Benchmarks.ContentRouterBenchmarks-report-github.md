```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 785.1 ns |   4.12 ns |  2.45 ns |  1.00 |    0.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 526.6 ns |   8.77 ns |  5.80 ns |  0.67 |    0.01 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 516.0 ns |   5.14 ns |  3.06 ns |  0.66 |    0.00 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 826.2 ns |   8.71 ns |  5.18 ns |  1.05 |    0.01 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 838.7 ns |   9.86 ns |  5.87 ns |  1.07 |    0.01 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 296.3 ns |   2.96 ns |  1.96 ns |  0.38 |    0.00 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 532.8 ns |   4.00 ns |  2.09 ns |  0.68 |    0.00 | 0.0153 |    1280 B |        1.42 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 805.5 ns |  45.71 ns |  2.51 ns |  1.00 |    0.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 543.4 ns | 167.49 ns |  9.18 ns |  0.67 |    0.01 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 515.8 ns |  91.79 ns |  5.03 ns |  0.64 |    0.01 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 831.6 ns | 284.49 ns | 15.59 ns |  1.03 |    0.02 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 833.0 ns |  58.72 ns |  3.22 ns |  1.03 |    0.00 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 303.6 ns | 118.01 ns |  6.47 ns |  0.38 |    0.01 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 550.7 ns |  95.41 ns |  5.23 ns |  0.68 |    0.01 | 0.0153 |    1280 B |        1.42 |
