```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev       | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-------------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     16.51 ns |      4.355 ns |     0.239 ns |     1.52 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     10.86 ns |      1.903 ns |     0.104 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 17,822.07 ns | 21,983.084 ns | 1,204.967 ns | 1,640.71 |   97.05 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     62.64 ns |      9.565 ns |     0.524 ns |     5.77 |    0.06 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     41.94 ns |     38.587 ns |     2.115 ns |     3.86 |    0.17 | 0.0086 |      - |     144 B |        1.80 |
