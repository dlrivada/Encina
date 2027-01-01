```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,068.1 ns |   2.51 ns | 1.66 ns |  1.00 | 0.0114 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   700.9 ns |   4.23 ns | 2.52 ns |  0.66 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   681.2 ns |   2.06 ns | 1.36 ns |  0.64 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,131.0 ns |   5.18 ns | 3.43 ns |  1.06 | 0.0114 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,145.8 ns |   4.67 ns | 3.09 ns |  1.07 | 0.0114 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   358.6 ns |   0.61 ns | 0.36 ns |  0.34 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   648.2 ns |   1.89 ns | 1.13 ns |  0.61 | 0.0153 |    1280 B |        1.23 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,090.0 ns | 150.06 ns | 8.23 ns |  1.00 | 0.0114 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   691.8 ns |  36.83 ns | 2.02 ns |  0.63 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   684.5 ns |  21.80 ns | 1.20 ns |  0.63 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,104.0 ns |  35.44 ns | 1.94 ns |  1.01 | 0.0114 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,142.4 ns |  90.44 ns | 4.96 ns |  1.05 | 0.0114 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   364.7 ns |  47.39 ns | 2.60 ns |  0.33 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   645.9 ns |  11.99 ns | 0.66 ns |  0.59 | 0.0153 |    1280 B |        1.23 |
