```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     20.17 ns |      5.110 ns |   0.280 ns |     1.32 |    0.10 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     15.30 ns |     24.210 ns |   1.327 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 16,324.05 ns | 16,983.443 ns | 930.920 ns | 1,072.35 |   93.78 | 0.3052 | 0.2747 |    5287 B |       47.21 |
| GenericTypeConstruction |     64.21 ns |     38.505 ns |   2.111 ns |     4.22 |    0.33 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     43.76 ns |     23.060 ns |   1.264 ns |     2.87 |    0.22 | 0.0105 |      - |     176 B |        1.57 |
