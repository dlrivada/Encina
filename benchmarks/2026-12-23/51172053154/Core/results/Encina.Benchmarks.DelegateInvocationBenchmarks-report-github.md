```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     29.48 ns |     6.227 ns |   0.341 ns |     1.42 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     20.76 ns |     3.502 ns |   0.192 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 92,536.93 ns | 5,602.221 ns | 307.077 ns | 4,456.90 |   37.98 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    114.92 ns |     3.647 ns |   0.200 ns |     5.54 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     71.06 ns |     7.579 ns |   0.415 ns |     3.42 |    0.03 | 0.0086 |      - |     144 B |        1.80 |
