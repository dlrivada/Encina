```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     28.44 ns |     5.630 ns |   0.309 ns |     1.32 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     21.50 ns |     4.895 ns |   0.268 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 94,887.15 ns | 4,910.871 ns | 269.181 ns | 4,413.93 |   49.12 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    125.63 ns |    44.470 ns |   2.438 ns |     5.84 |    0.12 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     79.35 ns |    29.259 ns |   1.604 ns |     3.69 |    0.08 | 0.0086 |      - |     144 B |        1.80 |
