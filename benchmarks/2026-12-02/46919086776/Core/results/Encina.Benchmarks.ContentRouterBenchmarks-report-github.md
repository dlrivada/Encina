```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,074.7 ns |   4.21 ns | 2.20 ns |  1.00 | 0.0114 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   762.5 ns |   5.24 ns | 3.47 ns |  0.71 | 0.0067 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   768.2 ns |   6.81 ns | 3.56 ns |  0.71 | 0.0067 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,122.3 ns |   6.08 ns | 4.02 ns |  1.04 | 0.0114 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,119.7 ns |   5.71 ns | 3.40 ns |  1.04 | 0.0114 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   369.4 ns |   0.98 ns | 0.65 ns |  0.34 | 0.0067 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   641.6 ns |   3.54 ns | 2.34 ns |  0.60 | 0.0153 |    1280 B |        1.31 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,056.5 ns |  52.73 ns | 2.89 ns |  1.00 | 0.0114 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   747.3 ns |  13.38 ns | 0.73 ns |  0.71 | 0.0067 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   747.3 ns | 112.58 ns | 6.17 ns |  0.71 | 0.0067 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,115.0 ns |  66.66 ns | 3.65 ns |  1.06 | 0.0114 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,110.1 ns |  13.13 ns | 0.72 ns |  1.05 | 0.0114 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   363.0 ns |   7.92 ns | 0.43 ns |  0.34 | 0.0067 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   628.0 ns |  15.75 ns | 0.86 ns |  0.59 | 0.0153 |    1280 B |        1.31 |
