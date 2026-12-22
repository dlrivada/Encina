```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     |   975.1 ns |   4.24 ns | 2.52 ns |  1.00 | 0.0095 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   622.7 ns |   2.34 ns | 1.55 ns |  0.64 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   614.2 ns |   2.16 ns | 1.43 ns |  0.63 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,030.4 ns |   3.85 ns | 2.54 ns |  1.06 | 0.0095 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,019.9 ns |   6.05 ns | 4.00 ns |  1.05 | 0.0095 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   355.8 ns |   1.25 ns | 0.74 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   638.1 ns |   1.83 ns | 1.21 ns |  0.65 | 0.0153 |    1280 B |        1.42 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           |   987.0 ns |  57.22 ns | 3.14 ns |  1.00 | 0.0095 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   623.7 ns |  39.37 ns | 2.16 ns |  0.63 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   614.7 ns | 123.18 ns | 6.75 ns |  0.62 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,027.5 ns |  27.81 ns | 1.52 ns |  1.04 | 0.0095 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,033.8 ns |  45.11 ns | 2.47 ns |  1.05 | 0.0095 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   357.3 ns |  15.83 ns | 0.87 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   638.3 ns |  30.65 ns | 1.68 ns |  0.65 | 0.0153 |    1280 B |        1.42 |
