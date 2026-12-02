```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     39.90 ns |    12.051 ns |   0.661 ns |     1.39 |    0.02 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     28.61 ns |     3.788 ns |   0.208 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 95,744.86 ns | 3,826.471 ns | 209.742 ns | 3,346.09 |   22.04 | 0.2441 | 0.1221 |    5275 B |       47.10 |
| GenericTypeConstruction |    126.69 ns |     9.783 ns |   0.536 ns |     4.43 |    0.03 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     79.13 ns |    15.892 ns |   0.871 ns |     2.77 |    0.03 | 0.0105 |      - |     176 B |        1.57 |
