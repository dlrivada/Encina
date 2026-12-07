```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.11 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error      | StdDev    | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     32.30 ns |   6.534 ns |  0.358 ns |     1.30 |    0.02 | 0.0013 |      - |     112 B |        1.00 |
| DirectCall              |     24.80 ns |   3.490 ns |  0.191 ns |     1.00 |    0.00 | 0.0013 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 26,118.61 ns | 794.703 ns | 43.560 ns | 1,053.09 |    7.22 | 0.0610 | 0.0305 |    5287 B |       47.21 |
| GenericTypeConstruction |    102.14 ns |  17.288 ns |  0.948 ns |     4.12 |    0.04 | 0.0020 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     69.77 ns |   3.432 ns |  0.188 ns |     2.81 |    0.02 | 0.0020 |      - |     176 B |        1.57 |
