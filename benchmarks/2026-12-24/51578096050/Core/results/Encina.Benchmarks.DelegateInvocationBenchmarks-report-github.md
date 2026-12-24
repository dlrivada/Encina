```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     16.94 ns |     6.435 ns |   0.353 ns |     1.51 |    0.06 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     11.20 ns |     9.143 ns |   0.501 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 16,759.77 ns | 7,568.709 ns | 414.866 ns | 1,498.46 |   65.14 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     60.27 ns |    24.968 ns |   1.369 ns |     5.39 |    0.23 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     38.59 ns |    21.802 ns |   1.195 ns |     3.45 |    0.16 | 0.0086 |      - |     144 B |        1.80 |
