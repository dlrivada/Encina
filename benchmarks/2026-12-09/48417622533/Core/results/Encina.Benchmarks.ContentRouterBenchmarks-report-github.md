```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 723.8 ns |  44.95 ns | 29.73 ns |  1.00 |    0.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 474.0 ns |  31.48 ns | 20.82 ns |  0.66 |    0.04 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 466.6 ns |  18.84 ns | 12.46 ns |  0.65 |    0.03 | 0.0062 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 738.0 ns |  13.97 ns |  7.31 ns |  1.02 |    0.04 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 739.3 ns |  22.18 ns | 13.20 ns |  1.02 |    0.04 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 263.2 ns |   2.60 ns |  1.72 ns |  0.36 |    0.01 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 484.3 ns |   5.50 ns |  3.28 ns |  0.67 |    0.03 | 0.0153 |    1280 B |        1.42 |
|                              |            |                |             |          |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 699.5 ns |  24.36 ns |  1.34 ns |  1.00 |    0.00 | 0.0105 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 482.3 ns | 529.46 ns | 29.02 ns |  0.69 |    0.04 | 0.0062 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 472.5 ns | 438.93 ns | 24.06 ns |  0.68 |    0.03 | 0.0062 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 732.9 ns |  29.78 ns |  1.63 ns |  1.05 |    0.00 | 0.0105 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 735.2 ns |  78.01 ns |  4.28 ns |  1.05 |    0.01 | 0.0105 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 265.0 ns |  13.89 ns |  0.76 ns |  0.38 |    0.00 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 518.1 ns | 201.23 ns | 11.03 ns |  0.74 |    0.01 | 0.0153 |    1280 B |        1.42 |
