```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     16.14 ns |     1.673 ns |   0.092 ns |     1.56 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     10.37 ns |     0.474 ns |   0.026 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 15,992.98 ns | 3,911.742 ns | 214.416 ns | 1,542.03 |   18.21 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     61.09 ns |     6.856 ns |   0.376 ns |     5.89 |    0.03 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     38.02 ns |    10.552 ns |   0.578 ns |     3.67 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
