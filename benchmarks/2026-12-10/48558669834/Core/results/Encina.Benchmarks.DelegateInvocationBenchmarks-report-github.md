```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     21.44 ns |     2.674 ns |   0.147 ns |     1.48 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.49 ns |     2.171 ns |   0.119 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 57,394.91 ns | 4,893.190 ns | 268.212 ns | 3,960.06 |   32.49 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     94.95 ns |    10.306 ns |   0.565 ns |     6.55 |    0.06 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     62.16 ns |    14.685 ns |   0.805 ns |     4.29 |    0.06 | 0.0086 |      - |     144 B |        1.80 |
