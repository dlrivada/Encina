```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.29GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     16.99 ns |     3.333 ns |   0.183 ns |     1.54 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     11.03 ns |     1.720 ns |   0.094 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 17,599.81 ns | 3,866.258 ns | 211.923 ns | 1,596.24 |   20.42 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     66.59 ns |    53.956 ns |   2.957 ns |     6.04 |    0.24 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     41.51 ns |     8.711 ns |   0.477 ns |     3.76 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
