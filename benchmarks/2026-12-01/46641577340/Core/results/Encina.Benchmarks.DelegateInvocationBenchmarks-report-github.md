```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev       | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-------------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     22.56 ns |     11.25 ns |     0.617 ns |     1.34 |    0.11 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     16.94 ns |     27.84 ns |     1.526 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 21,759.58 ns | 43,447.05 ns | 2,381.479 ns | 1,291.41 |  156.78 | 0.3052 | 0.2747 |    5287 B |       47.21 |
| GenericTypeConstruction |     73.67 ns |    128.21 ns |     7.028 ns |     4.37 |    0.49 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     48.44 ns |     57.31 ns |     3.142 ns |     2.87 |    0.27 | 0.0105 |      - |     176 B |        1.57 |
