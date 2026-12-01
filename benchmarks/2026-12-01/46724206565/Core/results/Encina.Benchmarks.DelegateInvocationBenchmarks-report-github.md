```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error      | StdDev    | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     19.98 ns |   1.955 ns |  0.107 ns |     1.39 |    0.01 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     14.39 ns |   0.457 ns |  0.025 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 15,057.45 ns | 475.161 ns | 26.045 ns | 1,046.22 |    2.22 | 0.3052 | 0.2747 |    5287 B |       47.21 |
| GenericTypeConstruction |     62.12 ns |  13.529 ns |  0.742 ns |     4.32 |    0.05 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     41.79 ns |  11.056 ns |  0.606 ns |     2.90 |    0.04 | 0.0105 |      - |     176 B |        1.57 |
