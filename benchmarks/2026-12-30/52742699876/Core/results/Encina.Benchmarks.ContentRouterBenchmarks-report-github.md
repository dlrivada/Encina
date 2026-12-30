```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,037.5 ns |   8.48 ns |  5.61 ns |  1.00 | 0.0114 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   664.9 ns |   5.78 ns |  3.82 ns |  0.64 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   656.6 ns |   2.98 ns |  1.97 ns |  0.63 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,086.8 ns |  11.50 ns |  7.61 ns |  1.05 | 0.0114 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,094.8 ns |   2.36 ns |  1.56 ns |  1.06 | 0.0114 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   345.4 ns |   5.05 ns |  3.34 ns |  0.33 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   616.8 ns |   7.30 ns |  4.83 ns |  0.59 | 0.0153 |    1280 B |        1.23 |
|                              |            |                |             |            |           |          |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,047.8 ns |  46.93 ns |  2.57 ns |  1.00 | 0.0114 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   674.7 ns |  77.38 ns |  4.24 ns |  0.64 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   665.6 ns |   1.76 ns |  0.10 ns |  0.64 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,075.5 ns |  24.65 ns |  1.35 ns |  1.03 | 0.0114 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,081.9 ns | 213.50 ns | 11.70 ns |  1.03 | 0.0114 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   344.1 ns |  30.27 ns |  1.66 ns |  0.33 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   613.7 ns | 109.57 ns |  6.01 ns |  0.59 | 0.0153 |    1280 B |        1.23 |
