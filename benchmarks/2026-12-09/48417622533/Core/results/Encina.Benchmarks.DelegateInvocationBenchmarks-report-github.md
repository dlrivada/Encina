```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     30.31 ns |     7.525 ns |   0.412 ns |     1.32 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     22.89 ns |     4.826 ns |   0.265 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 95,495.50 ns | 7,774.236 ns | 426.132 ns | 4,173.19 |   44.68 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    119.12 ns |    15.771 ns |   0.864 ns |     5.21 |    0.06 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     74.49 ns |     7.762 ns |   0.425 ns |     3.26 |    0.04 | 0.0086 |      - |     144 B |        1.80 |
