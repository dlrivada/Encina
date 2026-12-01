```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,072.7 ns |   7.99 ns | 4.18 ns |  1.00 | 0.0114 |     968 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   747.8 ns |   4.54 ns | 3.00 ns |  0.70 | 0.0067 |     568 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   749.5 ns |   3.34 ns | 2.21 ns |  0.70 | 0.0067 |     568 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,112.0 ns |   7.17 ns | 4.74 ns |  1.04 | 0.0114 |    1008 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,123.4 ns |   6.29 ns | 4.16 ns |  1.05 | 0.0114 |    1008 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   367.0 ns |   1.68 ns | 1.00 ns |  0.34 | 0.0067 |     576 B |        0.60 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   639.9 ns |   2.70 ns | 1.61 ns |  0.60 | 0.0153 |    1280 B |        1.32 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,053.3 ns | 135.09 ns | 7.40 ns |  1.00 | 0.0114 |     968 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   749.8 ns |  14.24 ns | 0.78 ns |  0.71 | 0.0067 |     568 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   746.9 ns | 100.28 ns | 5.50 ns |  0.71 | 0.0067 |     568 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,103.3 ns | 151.18 ns | 8.29 ns |  1.05 | 0.0114 |    1008 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,093.2 ns | 118.95 ns | 6.52 ns |  1.04 | 0.0114 |    1008 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   361.1 ns |  16.96 ns | 0.93 ns |  0.34 | 0.0067 |     576 B |        0.60 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   629.1 ns |  10.47 ns | 0.57 ns |  0.60 | 0.0153 |    1280 B |        1.32 |
