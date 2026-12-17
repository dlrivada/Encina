```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     27.73 ns |     5.471 ns |   0.300 ns |     1.34 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     20.62 ns |     6.068 ns |   0.333 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 95,755.14 ns | 7,178.721 ns | 393.490 ns | 4,643.67 |   67.20 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    132.60 ns |    18.888 ns |   1.035 ns |     6.43 |    0.10 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     73.40 ns |    15.310 ns |   0.839 ns |     3.56 |    0.06 | 0.0086 |      - |     144 B |        1.80 |
