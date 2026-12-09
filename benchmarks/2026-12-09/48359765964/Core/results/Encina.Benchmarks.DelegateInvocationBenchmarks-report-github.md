```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     18.22 ns |     2.686 ns |   0.147 ns |     1.54 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     11.86 ns |     2.773 ns |   0.152 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 18,918.60 ns | 6,751.489 ns | 370.072 ns | 1,595.64 |   32.33 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     69.04 ns |    15.036 ns |   0.824 ns |     5.82 |    0.09 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     42.79 ns |     5.732 ns |   0.314 ns |     3.61 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
