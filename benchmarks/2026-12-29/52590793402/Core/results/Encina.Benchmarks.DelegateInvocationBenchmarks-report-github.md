```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     23.57 ns |     4.879 ns |   0.267 ns |     1.42 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     16.54 ns |     4.108 ns |   0.225 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 61,770.32 ns | 5,830.303 ns | 319.579 ns | 3,734.87 |   46.97 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    118.06 ns |    37.139 ns |   2.036 ns |     7.14 |    0.14 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     66.90 ns |    10.415 ns |   0.571 ns |     4.05 |    0.06 | 0.0086 |      - |     144 B |        1.80 |
