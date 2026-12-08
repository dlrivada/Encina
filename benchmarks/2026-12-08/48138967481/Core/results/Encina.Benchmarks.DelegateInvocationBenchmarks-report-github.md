```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     28.43 ns |     3.145 ns |   0.172 ns |     1.29 |    0.01 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     22.07 ns |     2.303 ns |   0.126 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 56,807.89 ns | 5,765.967 ns | 316.052 ns | 2,573.83 |   17.80 | 0.3052 | 0.2441 |    5287 B |       47.21 |
| GenericTypeConstruction |    105.60 ns |    35.325 ns |   1.936 ns |     4.78 |    0.08 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     67.31 ns |     4.622 ns |   0.253 ns |     3.05 |    0.02 | 0.0105 |      - |     176 B |        1.57 |
