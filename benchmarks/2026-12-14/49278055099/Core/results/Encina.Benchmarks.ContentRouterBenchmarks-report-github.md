```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     |   979.6 ns |   8.25 ns | 5.46 ns |  1.00 | 0.0095 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   617.5 ns |   2.69 ns | 1.60 ns |  0.63 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   616.8 ns |   1.47 ns | 0.87 ns |  0.63 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,036.8 ns |   3.40 ns | 1.78 ns |  1.06 | 0.0095 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,042.2 ns |   7.17 ns | 4.74 ns |  1.06 | 0.0095 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   364.0 ns |   2.19 ns | 1.30 ns |  0.37 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   649.4 ns |   3.18 ns | 2.11 ns |  0.66 | 0.0153 |    1280 B |        1.42 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           |   996.7 ns | 123.27 ns | 6.76 ns |  1.00 | 0.0095 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   625.7 ns |  28.60 ns | 1.57 ns |  0.63 | 0.0057 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   632.3 ns |  76.24 ns | 4.18 ns |  0.63 | 0.0057 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,064.5 ns |  13.32 ns | 0.73 ns |  1.07 | 0.0095 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,048.9 ns |  27.14 ns | 1.49 ns |  1.05 | 0.0095 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   363.7 ns |  60.33 ns | 3.31 ns |  0.36 | 0.0067 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   646.2 ns |  62.35 ns | 3.42 ns |  0.65 | 0.0153 |    1280 B |        1.42 |
