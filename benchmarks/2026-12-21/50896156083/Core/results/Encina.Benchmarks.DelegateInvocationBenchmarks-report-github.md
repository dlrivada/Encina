```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     21.63 ns |     0.839 ns |   0.046 ns |     1.74 |    0.01 | 0.0010 |      - |      80 B |        1.00 |
| DirectCall              |     12.43 ns |     0.884 ns |   0.048 ns |     1.00 |    0.00 | 0.0009 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 24,944.53 ns | 1,827.537 ns | 100.173 ns | 2,006.92 |    9.74 | 0.0610 | 0.0305 |    5287 B |       66.09 |
| GenericTypeConstruction |     87.12 ns |    14.136 ns |   0.775 ns |     7.01 |    0.06 | 0.0017 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     58.22 ns |    11.029 ns |   0.605 ns |     4.68 |    0.05 | 0.0017 |      - |     144 B |        1.80 |
