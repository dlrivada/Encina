```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     27.88 ns |     2.026 ns |   0.111 ns |     1.31 |    0.04 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     21.33 ns |    12.501 ns |   0.685 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 95,909.75 ns | 7,020.698 ns | 384.828 ns | 4,499.39 |  128.35 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    116.58 ns |    38.042 ns |   2.085 ns |     5.47 |    0.18 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     74.80 ns |     4.060 ns |   0.223 ns |     3.51 |    0.10 | 0.0086 |      - |     144 B |        1.80 |
