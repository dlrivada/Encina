```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     20.94 ns |     1.907 ns |   0.105 ns |     1.48 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.15 ns |     2.391 ns |   0.131 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 57,209.14 ns | 2,451.261 ns | 134.362 ns | 4,043.39 |   33.33 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     99.87 ns |    13.496 ns |   0.740 ns |     7.06 |    0.07 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     62.83 ns |     9.145 ns |   0.501 ns |     4.44 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
