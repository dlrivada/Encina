```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     16.69 ns |     5.344 ns |   0.293 ns |     1.55 |    0.03 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     10.75 ns |     3.606 ns |   0.198 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 16,505.85 ns | 6,833.637 ns | 374.575 ns | 1,535.95 |   38.93 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     62.41 ns |    11.200 ns |   0.614 ns |     5.81 |    0.11 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     41.09 ns |    51.178 ns |   2.805 ns |     3.82 |    0.23 | 0.0086 |      - |     144 B |        1.80 |
