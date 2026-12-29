```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.25 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 766.2 ns |   2.69 ns | 1.78 ns |  1.00 | 0.0124 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 517.0 ns |   2.57 ns | 1.53 ns |  0.67 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 512.1 ns |   2.85 ns | 1.88 ns |  0.67 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 801.8 ns |   7.72 ns | 5.11 ns |  1.05 | 0.0124 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 797.3 ns |   3.82 ns | 2.52 ns |  1.04 | 0.0124 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 239.5 ns |   1.26 ns | 0.75 ns |  0.31 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 431.0 ns |   3.26 ns | 2.15 ns |  0.56 | 0.0153 |    1280 B |        1.23 |
|                              |            |                |             |          |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 763.3 ns | 103.54 ns | 5.68 ns |  1.00 | 0.0124 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           | 517.3 ns |  28.42 ns | 1.56 ns |  0.68 | 0.0076 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           | 514.2 ns |  13.63 ns | 0.75 ns |  0.67 | 0.0076 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 795.4 ns |  31.77 ns | 1.74 ns |  1.04 | 0.0124 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 796.9 ns |  35.08 ns | 1.92 ns |  1.04 | 0.0124 |    1080 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           | 245.2 ns |  16.40 ns | 0.90 ns |  0.32 | 0.0067 |     576 B |        0.55 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           | 430.5 ns |  57.34 ns | 3.14 ns |  0.56 | 0.0153 |    1280 B |        1.23 |
