```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.19GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     37.62 ns |    12.315 ns |   0.675 ns |     1.31 |    0.03 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     28.63 ns |    10.242 ns |   0.561 ns |     1.00 |    0.02 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 90,547.22 ns | 7,824.255 ns | 428.874 ns | 3,163.91 |   55.22 | 0.2441 | 0.1221 |    5275 B |       47.10 |
| GenericTypeConstruction |    131.80 ns |    12.206 ns |   0.669 ns |     4.61 |    0.08 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     81.80 ns |     8.285 ns |   0.454 ns |     2.86 |    0.05 | 0.0105 |      - |     176 B |        1.57 |
